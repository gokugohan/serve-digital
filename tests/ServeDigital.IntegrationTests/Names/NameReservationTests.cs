using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace ServeDigital.IntegrationTests.Names;

/// <summary>Name reservation and the Certificate of Admissibility (CAF) required before a new registration.</summary>
public class NameReservationTests : IClassFixture<ServeDigitalFactory>
{
    private readonly ServeDigitalFactory _factory;

    public NameReservationTests(ServeDigitalFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Request_IsPendingUntilApproved_ThenIssuesA60DayCertificate()
    {
        var applicant = await RegisterApplicantAsync();
        var name = UniqueName();

        var requested = await RequestAsync(applicant, name);
        Assert.Equal("Pending", requested.GetProperty("state").GetString());

        var officer = await _factory.CreateOfficerClientAsync();
        var approve = await officer.PostAsync($"/api/v1/name-reservations/{Id(requested)}/approve", null);
        var approved = await approve.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, approve.StatusCode);
        Assert.Equal("Valid", approved.GetProperty("state").GetString());
        Assert.StartsWith("CAF-", approved.GetProperty("certificateNumber").GetString());
        var validFor = approved.GetProperty("expiresAtUtc").GetDateTime() - approved.GetProperty("decidedAtUtc").GetDateTime();
        Assert.Equal(60, Math.Round(validFor.TotalDays));
    }

    [Fact]
    public async Task SameDistinctiveName_IsRefusedWhileReserved()
    {
        var first = await RegisterApplicantAsync();
        var second = await RegisterApplicantAsync();
        var core = $"Tasi Mane {Guid.NewGuid():N}";
        await RequestAsync(first, $"{core} Lda");

        // Legal-form words, case and punctuation do not make a name distinct
        var clash = await second.PostAsJsonAsync("/api/v1/name-reservations", new { name = $"{core.ToUpperInvariant()}, S.A." });

        Assert.Equal(HttpStatusCode.Conflict, clash.StatusCode);
    }

    [Fact]
    public async Task Applicant_CannotApproveOrIssueAtOnce()
    {
        var applicant = await RegisterApplicantAsync();
        var requested = await RequestAsync(applicant, UniqueName());

        var approve = await applicant.PostAsync($"/api/v1/name-reservations/{Id(requested)}/approve", null);
        var instant = await applicant.PostAsJsonAsync("/api/v1/name-reservations", new { name = UniqueName(), approveNow = true });

        Assert.Equal(HttpStatusCode.Forbidden, approve.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, instant.StatusCode);
    }

    [Fact]
    public async Task Officer_CanIssueAtTheCounterInOneStep()
    {
        var officer = await _factory.CreateOfficerClientAsync();

        var response = await officer.PostAsJsonAsync("/api/v1/name-reservations",
            new { name = UniqueName(), holderName = "Maria Soares", approveNow = true });
        var issued = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("Valid", issued.GetProperty("state").GetString());
        Assert.Equal("Maria Soares", issued.GetProperty("holderName").GetString());
    }

    [Fact]
    public async Task Submit_WithoutCertificate_OrWithSomeoneElses_IsRefused()
    {
        var owner = await RegisterApplicantAsync();
        var other = await RegisterApplicantAsync();
        var name = UniqueName();
        await _factory.ReserveNameAsync(owner, name);

        var noCertificate = await SubmitNewCaseAsync(other, UniqueName());
        var notTheirs = await SubmitNewCaseAsync(other, name);

        Assert.Equal(HttpStatusCode.BadRequest, noCertificate.StatusCode);
        Assert.Contains("name certificate", await noCertificate.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.BadRequest, notTheirs.StatusCode);
    }

    [Fact]
    public async Task Submit_HoldsTheCertificate_AndShowsItOnTheApplication()
    {
        var applicant = await RegisterApplicantAsync();
        var name = UniqueName();
        await _factory.ReserveNameAsync(applicant, name);

        var submit = await SubmitNewCaseAsync(applicant, name);
        submit.EnsureSuccessStatusCode();
        var caseId = submit.Headers.GetValues("X-Case-Id").Single();

        var detail = await applicant.GetFromJsonAsync<JsonElement>($"/api/v1/registration-cases/{caseId}");
        var certificate = detail.GetProperty("nameCertificate");
        Assert.Equal("InUse", certificate.GetProperty("state").GetString());
        Assert.StartsWith("CAF-", certificate.GetProperty("certificateNumber").GetString());
    }

    [Fact]
    public async Task Applicants_SeeOnlyTheirOwnRequests()
    {
        var mine = await RegisterApplicantAsync();
        var theirs = await RegisterApplicantAsync();
        var requested = await RequestAsync(theirs, UniqueName());

        var list = await mine.GetFromJsonAsync<JsonElement>("/api/v1/name-reservations?pageSize=100");

        Assert.DoesNotContain(list.GetProperty("items").EnumerateArray(), r => r.GetProperty("id").GetString() == Id(requested));
    }

    [Fact]
    public async Task PublicNameCheck_ShowsReservedNames_WithoutSigningIn()
    {
        var name = UniqueName();
        await _factory.ReserveNameAsync(await RegisterApplicantAsync(), name);
        var anonymous = _factory.CreateClient();

        var taken = await anonymous.GetFromJsonAsync<JsonElement>($"/api/v1/public/names?search={Uri.EscapeDataString(name)}");
        var free = await anonymous.GetFromJsonAsync<JsonElement>($"/api/v1/public/names?search={Uri.EscapeDataString(UniqueName())}");

        Assert.False(taken.GetProperty("available").GetBoolean());
        Assert.Contains(taken.GetProperty("matches").EnumerateArray(),
            m => m.GetProperty("name").GetString() == name && m.GetProperty("kind").GetString() == "Reserved");
        Assert.True(free.GetProperty("available").GetBoolean());
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static string UniqueName() => $"Naran {Guid.NewGuid():N}";

    private static string Id(JsonElement reservation) => reservation.GetProperty("id").GetString()!;

    private static async Task<JsonElement> RequestAsync(HttpClient client, string name)
    {
        var response = await client.PostAsJsonAsync("/api/v1/name-reservations", new { name });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    /// <summary>Creates a draft and submits it; the case ID is returned in an X-Case-Id header for convenience.</summary>
    private static async Task<HttpResponseMessage> SubmitNewCaseAsync(HttpClient client, string legalName)
    {
        var create = await client.PostAsJsonAsync("/api/v1/registration-cases", new { legalName, businessType = "SoleTrader" });
        create.EnsureSuccessStatusCode();
        var caseId = (await create.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
        await ServeDigitalFactory.AttachDocumentsForSubmissionAsync(client, caseId);
        var submit = await client.PostAsync($"/api/v1/registration-cases/{caseId}/submit", null);
        submit.Headers.Add("X-Case-Id", caseId);
        return submit;
    }

    private async Task<HttpClient> RegisterApplicantAsync()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });
        var response = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            displayName = "Name Test Applicant",
            email = $"names-{Guid.NewGuid():N}@example.tl",
            password = "Names1234",
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return client;
    }
}
