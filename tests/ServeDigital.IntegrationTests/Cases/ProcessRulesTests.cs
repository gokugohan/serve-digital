using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Xunit;

namespace ServeDigital.IntegrationTests.Cases;

/// <summary>
/// Online applications carry full details, applicants hear about every step, and the register of an
/// established business only changes through an approved application.
/// </summary>
public class ProcessRulesTests : IClassFixture<ServeDigitalFactory>
{
    private readonly ServeDigitalFactory _factory;

    public ProcessRulesTests(ServeDigitalFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task OnlineApplicant_FillsInTheirOwnApplication_ButNotSomeoneElses()
    {
        var owner = await RegisterApplicantAsync();
        var other = await RegisterApplicantAsync();
        var caseId = await StartAsync(owner);
        var before = await GetAsync(owner, $"/api/v1/registration-cases/{caseId}");
        Assert.True(before.GetProperty("application").GetProperty("missing").GetArrayLength() > 0);

        await Assert.ThrowsAsync<HttpRequestException>(() => ServeDigitalFactory.FillInApplicationAsync(other, caseId));
        var direct = await other.PutAsJsonAsync($"/api/v1/registration-cases/{caseId}/application", new
        {
            legalName = "Hijacked",
            businessType = "SoleTrader",
            applicant = new { fullName = "X", identificationType = "NationalId", identificationNumber = "1", phoneNumber = "1", capacity = "Owner" },
            address = new { municipality = "Dili", streetAddress = "Rua 1" },
            activities = Array.Empty<object>(),
            people = Array.Empty<object>(),
        });
        Assert.Equal(HttpStatusCode.Forbidden, direct.StatusCode);

        await ServeDigitalFactory.FillInApplicationAsync(owner, caseId);
        var after = await GetAsync(owner, $"/api/v1/registration-cases/{caseId}");
        Assert.Equal(0, after.GetProperty("application").GetProperty("missing").GetArrayLength());
    }

    [Fact]
    public async Task ApprovedOnlineRegistration_ArrivesOnTheRegisterComplete_AndTheApplicantIsToldEachStep()
    {
        var owner = await RegisterApplicantAsync();
        var officer = await _factory.CreateOfficerClientAsync();
        var admin = await _factory.CreateAdminClientAsync();
        var caseId = await StartAsync(owner);
        await SubmitAsync(owner, caseId);

        var noReason = await officer.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/completeness-review", new { outcome = "Incomplete" });
        Assert.Equal(HttpStatusCode.BadRequest, noReason.StatusCode);
        (await officer.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/completeness-review",
            new { outcome = "Incomplete", notes = new string('x', 990) + " ID COPY" })).EnsureSuccessStatusCode();
        var returned = await GetAsync(owner, $"/api/v1/registration-cases/{caseId}");
        Assert.EndsWith("ID COPY", returned.GetProperty("correctionRequests")[0].GetProperty("instructions").GetString());

        (await owner.PostAsync($"/api/v1/registration-cases/{caseId}/submit", null)).EnsureSuccessStatusCode();
        (await officer.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/correction-requests",
            new { instructions = new string('y', 2000), items = Array.Empty<object>() })).EnsureSuccessStatusCode();
        (await owner.PostAsync($"/api/v1/registration-cases/{caseId}/submit", null)).EnsureSuccessStatusCode();
        await ApproveAsync(officer, admin, caseId);

        Assert.Equal(
            ["Application approved", "Application under review", "Application received", "Application needs correction",
             "Application received", "Application needs correction", "Application received"],
            await TitlesAsync(owner, caseId));

        var businessId = (await GetAsync(owner, $"/api/v1/registration-cases/{caseId}")).GetProperty("businessRecordId").GetString();
        var record = await GetAsync(officer, $"/api/v1/business-records/{businessId}");
        Assert.Equal("Rua 1", record.GetProperty("registeredAddress").GetProperty("streetAddress").GetString());
        Assert.Equal(1, (await GetAsync(officer, $"/api/v1/business-records/{businessId}/activities")).GetArrayLength());
        Assert.Equal(1, (await GetAsync(officer, $"/api/v1/business-records/{businessId}/representatives")).GetArrayLength());
        // Everything was approved with the application, so none of it can be edited directly any more
        Assert.False(record.GetProperty("activitiesEditable").GetBoolean());
        Assert.False(record.GetProperty("peopleEditable").GetBoolean());
        (await officer.PostAsync($"/api/v1/business-records/{businessId}/certificates/registration", null)).EnsureSuccessStatusCode();
        (await officer.PostAsJsonAsync($"/api/v1/business-records/{businessId}/commencement", new { signedBy = "Ana" })).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task RejectedApplicant_IsToldWhy()
    {
        var owner = await RegisterApplicantAsync();
        var officer = await _factory.CreateOfficerClientAsync();
        var caseId = await StartAsync(owner);
        await SubmitAsync(owner, caseId);
        await ApproveAsync(officer, await _factory.CreateAdminClientAsync(), caseId, "Rejected");

        var list = await GetAsync(owner, "/api/v1/notifications?pageSize=30");
        var latest = list.GetProperty("items")[0];
        Assert.Equal("Application not approved", latest.GetProperty("title").GetString());
        Assert.Contains("Decision reasons", latest.GetProperty("message").GetString());
    }

    [Fact]
    public async Task EstablishedBusiness_RefusesDirectEdits()
    {
        var (_, businessId) = await ActiveBusinessAsync();
        var officer = await _factory.CreateOfficerClientAsync();
        var activity = (await GetAsync(officer, $"/api/v1/business-records/{businessId}/activities"))[0].GetProperty("id").GetString();
        var person = (await GetAsync(officer, $"/api/v1/business-records/{businessId}/representatives"))[0].GetProperty("id").GetString();
        var url = $"/api/v1/business-records/{businessId}";

        HttpResponseMessage[] attempts =
        [
            await officer.PostAsJsonAsync($"{url}/activities", new { economicActivityId = await _factory.ActivityIdAsync("4711") }),
            await officer.DeleteAsync($"{url}/activities/{activity}"),
            await officer.PostAsJsonAsync($"{url}/representatives", new { fullName = "X", identificationNumber = "1", role = "Owner" }),
            await officer.PostAsJsonAsync($"{url}/representatives/{person}/revoke", new { reason = "x" }),
            await officer.PutAsJsonAsync(url, new { legalName = "Quietly renamed", businessType = "SoleTrader" }),
        ];

        Assert.All(attempts, r => Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode));
    }

    [Fact]
    public async Task RegisterChange_TakesEffectOnlyWhenAnotherOfficerApproves_AndTheOwnerIsTold()
    {
        var (owner, businessId) = await ActiveBusinessAsync();
        var officer = await _factory.CreateOfficerClientAsync();
        var admin = await _factory.CreateAdminClientAsync();
        var oldActivity = (await GetAsync(officer, $"/api/v1/business-records/{businessId}/activities"))[0].GetProperty("id").GetString();
        var oldPerson = (await GetAsync(officer, $"/api/v1/business-records/{businessId}/representatives"))[0].GetProperty("id").GetString();
        object Change(object[] activities, object[] people) => new
        {
            businessRecordId = businessId,
            changeReason = "Business sold",
            addActivities = activities,
            endActivityIds = new[] { oldActivity },
            addPeople = people,
            removeRepresentativeIds = new[] { oldPerson },
        };
        object[] shop = [new { economicActivityId = await _factory.ActivityIdAsync("4711"), isPrimary = false }];
        object[] buyer = [new { fullName = "Novo Dono", identificationNumber = "777", role = "Owner", identificationType = "Passport", nationality = "Timorese" }];

        // The business may not be left without an activity or without anyone responsible for it
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/v1/registration-cases/register-changes", Change([], buyer))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/v1/registration-cases/register-changes", Change(shop, []))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.PostAsJsonAsync("/api/v1/registration-cases/register-changes", Change(shop, buyer))).StatusCode);

        var create = await admin.PostAsJsonAsync("/api/v1/registration-cases/register-changes", Change(shop, buyer));
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var caseId = (await create.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
        var detail = await GetAsync(officer, $"/api/v1/registration-cases/{caseId}");
        Assert.Equal(2, detail.GetProperty("application").GetProperty("removals").GetArrayLength());
        Assert.Equal("Business sold", detail.GetProperty("changeReason").GetString());

        await SubmitAsync(admin, caseId);
        await ReviewAsync(officer, caseId);
        Assert.Equal(oldActivity, (await GetAsync(officer, $"/api/v1/business-records/{businessId}/activities?onlyActive=true"))[0].GetProperty("id").GetString());

        // The administrator filed it and the officer reviewed it: neither may decide
        foreach (var involved in new[] { admin, officer })
            Assert.Equal(HttpStatusCode.BadRequest, (await DecideAsync(involved, caseId, "Approved")).StatusCode);
        var second = await SecondOfficerAsync();
        (await DecideAsync(second, caseId, "Approved")).EnsureSuccessStatusCode();

        var activity = Assert.Single((await GetAsync(officer, $"/api/v1/business-records/{businessId}/activities?onlyActive=true")).EnumerateArray());
        var person = Assert.Single((await GetAsync(officer, $"/api/v1/business-records/{businessId}/representatives?onlyActive=true")).EnumerateArray());
        Assert.Equal("4711", activity.GetProperty("activityCode").GetString());
        Assert.True(activity.GetProperty("isPrimary").GetBoolean());
        Assert.Equal("Novo Dono", person.GetProperty("fullName").GetString());
        Assert.Equal(["Application approved", "Application under review", "Application received"], await TitlesAsync(owner, businessId));

        var endorsement = await officer.PostAsync($"/api/v1/registration-cases/{caseId}/certificates/endorsement", null);
        Assert.Equal(HttpStatusCode.OK, endorsement.StatusCode);
    }

    [Fact]
    public async Task RenewingASuspendedBusiness_DoesNotLiftTheSuspension()
    {
        var (owner, businessId) = await ActiveBusinessAsync();
        var officer = await _factory.CreateOfficerClientAsync();
        (await officer.PostAsJsonAsync($"/api/v1/business-records/{businessId}/suspend", new { reason = "Inspection" })).EnsureSuccessStatusCode();
        var create = await owner.PostAsJsonAsync("/api/v1/registration-cases/renewals", new { businessRecordId = businessId });
        var caseId = (await create.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
        await SubmitAsync(owner, caseId);
        await ApproveAsync(officer, await _factory.CreateAdminClientAsync(), caseId);

        var record = await GetAsync(officer, $"/api/v1/business-records/{businessId}");
        Assert.Equal("Suspended", record.GetProperty("status").GetString());
        Assert.NotEqual(JsonValueKind.Null, record.GetProperty("expirationDateUtc").ValueKind);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static Task<JsonElement> GetAsync(HttpClient client, string url) => client.GetFromJsonAsync<JsonElement>(url);

    /// <summary>Titles of the notifications about one application or business, newest first.</summary>
    private static async Task<string?[]> TitlesAsync(HttpClient client, string relatedId) =>
        (await GetAsync(client, "/api/v1/notifications?pageSize=50")).GetProperty("items").EnumerateArray()
            .Where(n => n.GetProperty("relatedEntityId").GetString() == relatedId)
            .Select(n => n.GetProperty("title").GetString())
            .ToArray();

    private async Task<string> StartAsync(HttpClient applicant)
    {
        var name = $"Process {Guid.NewGuid():N}";
        await _factory.ReserveNameAsync(applicant, name);
        var create = await applicant.PostAsJsonAsync("/api/v1/registration-cases", new { legalName = name, businessType = "SoleTrader" });
        create.EnsureSuccessStatusCode();
        return (await create.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
    }

    private static async Task SubmitAsync(HttpClient client, string caseId)
    {
        await ServeDigitalFactory.AttachDocumentsForSubmissionAsync(client, caseId);
        (await client.PostAsync($"/api/v1/registration-cases/{caseId}/submit", null)).EnsureSuccessStatusCode();
    }

    private static async Task ReviewAsync(HttpClient reviewer, string caseId)
    {
        (await reviewer.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/completeness-review", new { outcome = "Complete" })).EnsureSuccessStatusCode();
        (await reviewer.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/reviews", new { findings = "OK" })).EnsureSuccessStatusCode();
    }

    private static Task<HttpResponseMessage> DecideAsync(HttpClient decider, string caseId, string outcome) =>
        decider.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/decisions", new { outcome, reasons = "Decision reasons" });

    private static async Task ApproveAsync(HttpClient reviewer, HttpClient decider, string caseId, string outcome = "Approved")
    {
        await ReviewAsync(reviewer, caseId);
        (await DecideAsync(decider, caseId, outcome)).EnsureSuccessStatusCode();
    }

    private async Task<(HttpClient Owner, string BusinessId)> ActiveBusinessAsync()
    {
        var owner = await RegisterApplicantAsync();
        var officer = await _factory.CreateOfficerClientAsync();
        var caseId = await StartAsync(owner);
        await SubmitAsync(owner, caseId);
        await ApproveAsync(officer, await _factory.CreateAdminClientAsync(), caseId);
        var businessId = (await GetAsync(officer, $"/api/v1/registration-cases/{caseId}")).GetProperty("businessRecordId").GetString()!;
        (await _factory.CommenceAsync(officer, businessId)).EnsureSuccessStatusCode();
        return (owner, businessId);
    }

    private async Task<HttpClient> RegisterApplicantAsync() =>
        await _factory.CreateUserClientAsync($"process-{Guid.NewGuid():N}@example.tl", "Applicant");

    private async Task<HttpClient> SecondOfficerAsync() =>
        await _factory.CreateUserClientAsync($"officer-{Guid.NewGuid():N}@example.tl", "RegistrationOfficer");
}
