using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ServeDigital.Infrastructure.Persistence;
using Xunit;

namespace ServeDigital.IntegrationTests.Portal;

/// <summary>
/// Applicant self-service: registration, draft editing, and ownership rules that keep
/// one applicant from acting on another applicant's applications, documents or businesses.
/// </summary>
public class ApplicantPortalTests : IClassFixture<ServeDigitalFactory>
{
    private readonly ServeDigitalFactory _factory;

    public ApplicantPortalTests(ServeDigitalFactory factory)
    {
        _factory = factory;
    }

    // ── Registration ──────────────────────────────────────────────────────────

    [Fact]
    public async Task Register_CreatesSignedInApplicant()
    {
        var (client, email) = await RegisterApplicantAsync();

        var session = await client.GetFromJsonAsync<JsonElement>("/api/v1/auth/session");

        Assert.True(session.GetProperty("authenticated").GetBoolean());
        var user = session.GetProperty("user");
        Assert.Equal(email, user.GetProperty("email").GetString());
        Assert.Equal(new[] { "Applicant" }, user.GetProperty("roles").EnumerateArray().Select(r => r.GetString()!).ToArray());
    }

    [Fact]
    public async Task Register_WithExistingEmail_Returns409()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            displayName = "Duplicate",
            email = ServeDigitalFactory.OfficerEmail,
            password = "Password123",
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Register_WithWeakPassword_Returns400()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            displayName = "Weak",
            email = $"weak-{Guid.NewGuid():N}@example.tl",
            password = "short",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ── Applications ──────────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateDraft_ByOwner_ChangesNameAndType()
    {
        var (client, _) = await RegisterApplicantAsync();
        var caseId = await CreateCaseAsync(client);

        var response = await client.PutAsJsonAsync($"/api/v1/registration-cases/{caseId}", new
        {
            legalName = "Renamed Trading Lda",
            businessType = "SingleShareholderCompany",
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var detail = await client.GetFromJsonAsync<JsonElement>($"/api/v1/registration-cases/{caseId}");
        Assert.Equal("Renamed Trading Lda", detail.GetProperty("legalName").GetString());
        Assert.Equal("SingleShareholderCompany", detail.GetProperty("businessType").GetString());
    }

    [Fact]
    public async Task UpdateDraft_AfterSubmission_Returns400()
    {
        var (client, _) = await RegisterApplicantAsync();
        var caseId = await CreateCaseAsync(client, reserveName: true);
        await ServeDigitalFactory.AttachDocumentsForSubmissionAsync(client, caseId);
        (await client.PostAsync($"/api/v1/registration-cases/{caseId}/submit", null)).EnsureSuccessStatusCode();

        var response = await client.PutAsJsonAsync($"/api/v1/registration-cases/{caseId}", new
        {
            legalName = "Too Late Lda",
            businessType = "SoleTrader",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task OnlineApplication_WithoutRequiredDocuments_CannotBeSubmittedOrFoundComplete()
    {
        var (client, _) = await RegisterApplicantAsync();
        var caseId = await CreateCaseAsync(client, reserveName: true);

        var noDocuments = await client.PostAsync($"/api/v1/registration-cases/{caseId}/submit", null);
        Assert.Equal(HttpStatusCode.BadRequest, noDocuments.StatusCode);
        Assert.Contains("Required documents are missing", await noDocuments.Content.ReadAsStringAsync());

        await ServeDigitalFactory.AttachDocumentsForSubmissionAsync(client, caseId);
        (await client.PostAsync($"/api/v1/registration-cases/{caseId}/submit", null)).EnsureSuccessStatusCode();

        // An application submitted before documents were enforced online may still lack them
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await db.Documents.Where(d => d.CaseId == Guid.Parse(caseId)).ExecuteDeleteAsync();
        }
        var officer = await _factory.CreateOfficerClientAsync();
        var complete = await officer.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/completeness-review",
            new { outcome = "Complete" });
        var incomplete = await officer.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/completeness-review",
            new { outcome = "Incomplete", notes = "Documents missing" });

        Assert.Equal(HttpStatusCode.BadRequest, complete.StatusCode);
        Assert.Equal(HttpStatusCode.OK, incomplete.StatusCode);
    }

    [Fact]
    public async Task OtherApplicant_CannotSubmitEditOrViewTheCase()
    {
        var (owner, _) = await RegisterApplicantAsync();
        var (other, _) = await RegisterApplicantAsync();
        var caseId = await CreateCaseAsync(owner);

        var submit = await other.PostAsync($"/api/v1/registration-cases/{caseId}/submit", null);
        var edit = await other.PutAsJsonAsync($"/api/v1/registration-cases/{caseId}", new
        {
            legalName = "Hijacked Lda",
            businessType = "SoleTrader",
        });
        var view = await other.GetAsync($"/api/v1/registration-cases/{caseId}");
        var list = await other.GetFromJsonAsync<JsonElement>("/api/v1/registration-cases?pageSize=100");

        Assert.Equal(HttpStatusCode.Forbidden, submit.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, edit.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, view.StatusCode);
        Assert.DoesNotContain(list.GetProperty("items").EnumerateArray(), i => i.GetProperty("id").GetString() == caseId);
    }

    [Fact]
    public async Task ApplicantView_HidesInternalReviewButKeepsDecisionReasons()
    {
        var (applicant, _) = await RegisterApplicantAsync();
        await RegisterAndApproveBusinessAsync(applicant);
        var list = await applicant.GetFromJsonAsync<JsonElement>("/api/v1/registration-cases?status=Approved");
        var caseId = list.GetProperty("items")[0].GetProperty("id").GetString();

        var asApplicant = await applicant.GetFromJsonAsync<JsonElement>($"/api/v1/registration-cases/{caseId}");
        var officer = await _factory.CreateOfficerClientAsync();
        var asOfficer = await officer.GetFromJsonAsync<JsonElement>($"/api/v1/registration-cases/{caseId}");

        Assert.Equal(0, asApplicant.GetProperty("reviews").GetArrayLength());
        Assert.Equal(0, asApplicant.GetProperty("completenessReviews").GetArrayLength());
        Assert.Equal(1, asApplicant.GetProperty("decisions").GetArrayLength());
        Assert.Equal(1, asOfficer.GetProperty("reviews").GetArrayLength());
        Assert.Equal(1, asOfficer.GetProperty("completenessReviews").GetArrayLength());
    }

    // ── Documents ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task Applicant_CanUploadListAndDownloadOwnDraftDocuments()
    {
        var (client, _) = await RegisterApplicantAsync();
        var caseId = await CreateCaseAsync(client);

        var upload = await UploadAsync(client, caseId);
        Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
        var documentId = (await upload.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("documentId").GetString();

        var list = await client.GetFromJsonAsync<JsonElement>($"/api/v1/documents?caseId={caseId}");
        var download = await client.GetAsync($"/api/v1/documents/{documentId}/download");

        Assert.Equal(1, list.GetProperty("totalCount").GetInt32());
        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        Assert.Equal("Proof of ownership", await download.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Applicant_CannotUploadAfterSubmissionOrWithoutCase()
    {
        var (client, _) = await RegisterApplicantAsync();
        var caseId = await CreateCaseAsync(client, reserveName: true);
        await ServeDigitalFactory.AttachDocumentsForSubmissionAsync(client, caseId);
        (await client.PostAsync($"/api/v1/registration-cases/{caseId}/submit", null)).EnsureSuccessStatusCode();

        var afterSubmit = await UploadAsync(client, caseId);
        var withoutCase = await UploadAsync(client, null);

        Assert.Equal(HttpStatusCode.BadRequest, afterSubmit.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, withoutCase.StatusCode);
    }

    [Fact]
    public async Task OtherApplicant_CannotSeeOrAddDocuments()
    {
        var (owner, _) = await RegisterApplicantAsync();
        var (other, _) = await RegisterApplicantAsync();
        var caseId = await CreateCaseAsync(owner);
        var upload = await UploadAsync(owner, caseId);
        var documentId = (await upload.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("documentId").GetString();

        var list = await other.GetAsync($"/api/v1/documents?caseId={caseId}");
        var listAll = await other.GetAsync("/api/v1/documents");
        var detail = await other.GetAsync($"/api/v1/documents/{documentId}");
        var download = await other.GetAsync($"/api/v1/documents/{documentId}/download");
        var add = await UploadAsync(other, caseId);

        Assert.Equal(HttpStatusCode.Forbidden, list.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, listAll.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, detail.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, download.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, add.StatusCode);
    }

    // ── Businesses ────────────────────────────────────────────────────────────

    [Fact]
    public async Task ApprovedRegistration_AppearsInMyBusinesses_AndOnlyOwnerCanAmend()
    {
        var (owner, _) = await RegisterApplicantAsync();
        var (other, _) = await RegisterApplicantAsync();
        var businessId = await RegisterAndApproveBusinessAsync(owner);

        var mine = await owner.GetFromJsonAsync<JsonElement>("/api/v1/my/businesses");
        var theirs = await other.GetFromJsonAsync<JsonElement>("/api/v1/my/businesses");
        Assert.Contains(mine.EnumerateArray(), b => b.GetProperty("id").GetString() == businessId);
        Assert.Empty(theirs.EnumerateArray());

        var newName = $"Amended {Guid.NewGuid():N} Lda";
        await _factory.ReserveNameAsync(owner, newName);
        var amendment = new
        {
            businessRecordId = businessId,
            legalName = newName,
            businessType = "LimitedLiabilityCompany",
            changeReason = "Change of trading name",
        };
        var byOther = await other.PostAsJsonAsync("/api/v1/registration-cases/amendments", amendment);
        var renewByOther = await other.PostAsJsonAsync("/api/v1/registration-cases/renewals", new { businessRecordId = businessId });
        var byOwner = await owner.PostAsJsonAsync("/api/v1/registration-cases/amendments", amendment);

        Assert.Equal(HttpStatusCode.Forbidden, byOther.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, renewByOther.StatusCode);
        Assert.Equal(HttpStatusCode.Created, byOwner.StatusCode);

        var mineAfter = await owner.GetFromJsonAsync<JsonElement>("/api/v1/my/businesses");
        var entry = mineAfter.EnumerateArray().Single(b => b.GetProperty("id").GetString() == businessId);
        Assert.True(entry.GetProperty("hasOpenApplication").GetBoolean());
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private async Task<(HttpClient Client, string Email)> RegisterApplicantAsync()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true,
        });
        var email = $"applicant-{Guid.NewGuid():N}@example.tl";
        var response = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            displayName = "Portal Test Applicant",
            email,
            password = "Portal1234",
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (client, email);
    }

    /// <summary>Starts a draft; <paramref name="reserveName"/> first obtains the CAF needed to submit it.</summary>
    private async Task<string> CreateCaseAsync(HttpClient client, bool reserveName = false)
    {
        var legalName = $"Portal Test {Guid.NewGuid():N}";
        if (reserveName) await _factory.ReserveNameAsync(client, legalName);
        var response = await client.PostAsJsonAsync("/api/v1/registration-cases", new
        {
            legalName,
            businessType = "LimitedLiabilityCompany",
        });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
    }

    private static Task<HttpResponseMessage> UploadAsync(HttpClient client, string? caseId)
    {
        var content = new MultipartFormDataContent();
        var file = new ByteArrayContent(Encoding.UTF8.GetBytes("Proof of ownership"));
        file.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
        content.Add(file, "File", "proof.txt");
        content.Add(new StringContent("Proof of address"), "Title");
        content.Add(new StringContent("ProofOfAddress"), "DocumentType");
        if (caseId is not null) content.Add(new StringContent(caseId), "CaseId");
        return client.PostAsync("/api/v1/documents", content);
    }

    private async Task<string> RegisterAndApproveBusinessAsync(HttpClient applicant)
    {
        var caseId = await CreateCaseAsync(applicant, reserveName: true);
        await ServeDigitalFactory.AttachDocumentsForSubmissionAsync(applicant, caseId);
        (await applicant.PostAsync($"/api/v1/registration-cases/{caseId}/submit", null)).EnsureSuccessStatusCode();

        var officer = await _factory.CreateOfficerClientAsync();
        (await officer.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/completeness-review",
            new { outcome = "Complete", notes = "All present" })).EnsureSuccessStatusCode();
        (await officer.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/reviews",
            new { findings = "Meets requirements", recommendation = "Approve" })).EnsureSuccessStatusCode();
        (await (await _factory.CreateAdminClientAsync()).PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/decisions",
            new { outcome = "Approved", reasons = "Compliant" })).EnsureSuccessStatusCode();

        // Approval creates the business as a draft; it becomes active when the certificate is collected
        var detail = await officer.GetFromJsonAsync<JsonElement>($"/api/v1/registration-cases/{caseId}");
        var businessId = detail.GetProperty("businessRecordId").GetString()!;
        (await _factory.CommenceAsync(officer, businessId)).EnsureSuccessStatusCode();
        return businessId;
    }
}
