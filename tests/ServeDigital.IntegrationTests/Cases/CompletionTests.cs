using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace ServeDigital.IntegrationTests.Cases;

/// <summary>Receipt on submission, certificate collection with commencement, and adding activities later.</summary>
public class CompletionTests : IClassFixture<ServeDigitalFactory>
{
    private readonly ServeDigitalFactory _factory;

    public CompletionTests(ServeDigitalFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Submission_IssuesAReceiptWithACollectionDate()
    {
        var applicant = await RegisterApplicantAsync();
        var caseId = await SubmitRegistrationAsync(applicant);

        var detail = await applicant.GetFromJsonAsync<JsonElement>($"/api/v1/registration-cases/{caseId}");

        Assert.StartsWith("REC-", detail.GetProperty("receiptNumber").GetString());
        var submitted = detail.GetProperty("submittedAtUtc").GetDateTime();
        var due = detail.GetProperty("collectionDueAtUtc").GetDateTime();
        Assert.InRange((due - submitted).TotalDays, 5, 9); // 5 working days, plus any weekend
    }

    [Fact]
    public async Task ApprovedBusiness_BecomesActiveOnlyWhenCommencementIsDeclared()
    {
        var applicant = await RegisterApplicantAsync();
        var businessId = await ApproveAsync(await SubmitRegistrationAsync(applicant));
        var officer = await _factory.CreateOfficerClientAsync();

        var direct = await officer.PostAsync($"/api/v1/business-records/{businessId}/activate", null);
        Assert.Equal(HttpStatusCode.BadRequest, direct.StatusCode);

        var declared = await officer.PostAsJsonAsync($"/api/v1/business-records/{businessId}/commencement", new { signedBy = "Ana Pereira" });
        Assert.Equal(HttpStatusCode.OK, declared.StatusCode);

        var record = await officer.GetFromJsonAsync<JsonElement>($"/api/v1/business-records/{businessId}");
        Assert.Equal("Active", record.GetProperty("status").GetString());
        Assert.Equal("Ana Pereira", record.GetProperty("commencementDeclaredBy").GetString());
        Assert.Contains(record.GetProperty("history").EnumerateArray(),
            h => h.GetProperty("fieldName").GetString() == "CommencementDeclared" &&
                 h.GetProperty("newValue").GetString()!.Contains("5611"));
    }

    [Fact]
    public async Task Owner_CanApplyToAddAnActivity_WhichIsAddedOnApproval()
    {
        var owner = await RegisterApplicantAsync();
        var other = await RegisterApplicantAsync();
        var businessId = await ApproveAsync(await SubmitRegistrationAsync(owner));
        var officer = await _factory.CreateOfficerClientAsync();
        (await _factory.CommenceAsync(officer, businessId)).EnsureSuccessStatusCode();
        var shop = await _factory.ActivityIdAsync("4711");
        var request = new { businessRecordId = businessId, activities = new[] { new { economicActivityId = shop, isPrimary = false } } };

        var byOther = await other.PostAsJsonAsync("/api/v1/registration-cases/activity-additions", request);
        var create = await owner.PostAsJsonAsync("/api/v1/registration-cases/activity-additions", request);

        Assert.Equal(HttpStatusCode.Forbidden, byOther.StatusCode);
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var caseId = (await create.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
        await ServeDigitalFactory.AttachDocumentsForSubmissionAsync(owner, caseId);
        (await owner.PostAsync($"/api/v1/registration-cases/{caseId}/submit", null)).EnsureSuccessStatusCode();
        await ProcessAndApproveAsync(caseId);

        var activities = await officer.GetFromJsonAsync<JsonElement>($"/api/v1/business-records/{businessId}/activities");
        Assert.Contains(activities.EnumerateArray(), a => a.GetProperty("activityCode").GetString() == "4711");
        Assert.Contains(activities.EnumerateArray(),
            a => a.GetProperty("activityCode").GetString() == "5611" && a.GetProperty("isPrimary").GetBoolean());
    }

    [Fact]
    public async Task ActivityTheBusinessAlreadyHas_CannotBeRequestedAgain()
    {
        var owner = await RegisterApplicantAsync();
        var businessId = await ApproveAsync(await SubmitRegistrationAsync(owner));
        (await _factory.CommenceAsync(await _factory.CreateOfficerClientAsync(), businessId)).EnsureSuccessStatusCode();
        var restaurant = await _factory.ActivityIdAsync("5611");

        var response = await owner.PostAsJsonAsync("/api/v1/registration-cases/activity-additions",
            new { businessRecordId = businessId, activities = new[] { new { economicActivityId = restaurant, isPrimary = false } } });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private async Task<string> SubmitRegistrationAsync(HttpClient applicant)
    {
        var name = $"Completion {Guid.NewGuid():N}";
        await _factory.ReserveNameAsync(applicant, name);
        var create = await applicant.PostAsJsonAsync("/api/v1/registration-cases", new { legalName = name, businessType = "SoleTrader" });
        create.EnsureSuccessStatusCode();
        var caseId = (await create.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
        await ServeDigitalFactory.AttachDocumentsForSubmissionAsync(applicant, caseId);
        (await applicant.PostAsync($"/api/v1/registration-cases/{caseId}/submit", null)).EnsureSuccessStatusCode();
        return caseId;
    }

    /// <summary>Processes and approves a new registration; returns the new business, which carries activity 5611.</summary>
    private async Task<string> ApproveAsync(string caseId)
    {
        await ProcessAndApproveAsync(caseId);
        var officer = await _factory.CreateOfficerClientAsync();
        var detail = await officer.GetFromJsonAsync<JsonElement>($"/api/v1/registration-cases/{caseId}");
        var businessId = detail.GetProperty("businessRecordId").GetString()!;
        var restaurant = await _factory.ActivityIdAsync("5611");
        (await officer.PostAsJsonAsync($"/api/v1/business-records/{businessId}/activities",
            new { economicActivityId = restaurant, isPrimary = true })).EnsureSuccessStatusCode();
        return businessId;
    }

    private async Task ProcessAndApproveAsync(string caseId)
    {
        var officer = await _factory.CreateOfficerClientAsync();
        (await officer.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/completeness-review",
            new { outcome = "Complete" })).EnsureSuccessStatusCode();
        (await officer.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/reviews",
            new { findings = "OK", recommendation = "Approve" })).EnsureSuccessStatusCode();
        (await (await _factory.CreateAdminClientAsync()).PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/decisions",
            new { outcome = "Approved", reasons = "Compliant" })).EnsureSuccessStatusCode();
    }

    private async Task<HttpClient> RegisterApplicantAsync()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });
        var response = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            displayName = "Completion Applicant",
            email = $"complete-{Guid.NewGuid():N}@example.tl",
            password = "Complete1234",
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return client;
    }
}
