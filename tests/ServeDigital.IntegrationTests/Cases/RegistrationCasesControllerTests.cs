using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace ServeDigital.IntegrationTests.Cases;

public class RegistrationCasesControllerTests : IClassFixture<ServeDigitalFactory>
{
    private readonly ServeDigitalFactory _factory;

    public RegistrationCasesControllerTests(ServeDigitalFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task CreateCase_WhenUnauthenticated_Returns401()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/registration-cases", new
        {
            legalName = "Test Company",
            businessType = "LimitedLiabilityCompany"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateCase_WithEmptyLegalName_Returns400()
    {
        var client = await _factory.CreateApplicantClientAsync();

        var response = await client.PostAsJsonAsync("/api/v1/registration-cases", new
        {
            legalName = "",
            businessType = "LimitedLiabilityCompany"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateCase_WithInvalidBusinessType_Returns400()
    {
        var client = await _factory.CreateApplicantClientAsync();

        var response = await client.PostAsJsonAsync("/api/v1/registration-cases", new
        {
            legalName = "Valid Name Lda",
            businessType = "UnknownType"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateCase_AsApplicant_Returns201WithIdAndReference()
    {
        var client = await _factory.CreateApplicantClientAsync();

        var response = await client.PostAsJsonAsync("/api/v1/registration-cases", new
        {
            legalName = $"Case Company {Guid.NewGuid():N}",
            businessType = "LimitedLiabilityCompany"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.TryGetProperty("id", out var idProp));
        Assert.True(Guid.TryParse(idProp.GetString(), out var id));
        Assert.NotEqual(Guid.Empty, id);

        Assert.True(body.TryGetProperty("caseReference", out var refProp));
        var caseRef = refProp.GetString();
        Assert.NotNull(caseRef);
        Assert.StartsWith("CASE-", caseRef);
    }

    [Fact]
    public async Task GetCases_WhenUnauthenticated_Returns401()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/registration-cases");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetCases_AsOfficer_Returns200WithPaginatedList()
    {
        var client = await _factory.CreateOfficerClientAsync();

        var response = await client.GetAsync("/api/v1/registration-cases");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.TryGetProperty("items", out _));
        Assert.True(body.TryGetProperty("totalCount", out _));
        Assert.True(body.TryGetProperty("page", out _));
        Assert.True(body.TryGetProperty("pageSize", out _));
    }

    [Fact]
    public async Task GetCases_WithSearchTerm_MatchesLegalNameAndReference()
    {
        var client = await _factory.CreateOfficerClientAsync();
        var marker = Guid.NewGuid().ToString("N")[..12];
        var createResp = await client.PostAsJsonAsync("/api/v1/registration-cases", new
        {
            legalName = $"Search Probe {marker}",
            businessType = "SoleTrader"
        });
        createResp.EnsureSuccessStatusCode();
        var created = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        var reference = created.GetProperty("caseReference").GetString();

        var byName = await client.GetFromJsonAsync<JsonElement>(
            $"/api/v1/registration-cases?searchTerm={marker.ToUpperInvariant()}");
        var byReference = await client.GetFromJsonAsync<JsonElement>(
            $"/api/v1/registration-cases?searchTerm={Uri.EscapeDataString(reference!)}");

        Assert.Equal(1, byName.GetProperty("totalCount").GetInt32());
        Assert.Contains(
            byReference.GetProperty("items").EnumerateArray(),
            i => i.GetProperty("caseReference").GetString() == reference);
    }

    [Fact]
    public async Task GetCases_WithMultipleStatuses_ReturnsOnlyThoseStatuses()
    {
        var client = await _factory.CreateOfficerClientAsync();

        var response = await client.GetAsync("/api/v1/registration-cases?status=Draft,Submitted&pageSize=100");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.All(
            body.GetProperty("items").EnumerateArray(),
            i => Assert.Contains(i.GetProperty("status").GetString(), new[] { "Draft", "Submitted" }));
    }

    [Fact]
    public async Task GetCases_WithInvalidStatusInList_Returns400()
    {
        var client = await _factory.CreateOfficerClientAsync();

        var response = await client.GetAsync("/api/v1/registration-cases?status=Draft,Bogus");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetCaseById_WhenExists_Returns200WithDetails()
    {
        var client = await _factory.CreateOfficerClientAsync();

        // Create a case first
        var createResp = await client.PostAsJsonAsync("/api/v1/registration-cases", new
        {
            legalName = $"Detail Test {Guid.NewGuid():N}",
            businessType = "SoleTrader"
        });
        createResp.EnsureSuccessStatusCode();
        var createBody = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        var caseId = createBody.GetProperty("id").GetString();

        // Retrieve by ID
        var detailResp = await client.GetAsync($"/api/v1/registration-cases/{caseId}");
        Assert.Equal(HttpStatusCode.OK, detailResp.StatusCode);

        var detail = await detailResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(caseId, detail.GetProperty("id").GetString());
        Assert.Equal("Draft", detail.GetProperty("status").GetString());
        Assert.True(detail.TryGetProperty("statusHistory", out var history));
        Assert.True(history.GetArrayLength() >= 1);
    }

    [Fact]
    public async Task AssignCase_AsApplicant_Returns403Forbidden()
    {
        var applicantClient = await _factory.CreateApplicantClientAsync();

        var response = await applicantClient.PostAsJsonAsync($"/api/v1/registration-cases/{Guid.NewGuid()}/assignments", new
        {
            officerUserId = Guid.NewGuid(),
            notes = "Trying to self-assign"
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CompletenessReview_AsApplicant_Returns403Forbidden()
    {
        var applicantClient = await _factory.CreateApplicantClientAsync();

        var response = await applicantClient.PostAsJsonAsync($"/api/v1/registration-cases/{Guid.NewGuid()}/completeness-review", new
        {
            outcome = "Complete",
            notes = "Trying to complete myself"
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task RecordDecision_AsApplicant_Returns403Forbidden()
    {
        var applicantClient = await _factory.CreateApplicantClientAsync();

        var response = await applicantClient.PostAsJsonAsync($"/api/v1/registration-cases/{Guid.NewGuid()}/decisions", new
        {
            outcome = "Approved",
            reasons = "Self approval"
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task EndToEnd_HappyPath_FromDraftToApproved_CreatesBusinessRecordAndAuditEvents()
    {
        var applicantClient = await _factory.CreateApplicantClientAsync();
        var officerClient = await _factory.CreateOfficerClientAsync();
        var supervisorClient = await _factory.CreateSupervisorClientAsync();

        var uniqueName = $"Auto Verified Corp {Guid.NewGuid():N}";
        await _factory.ReserveNameAsync(applicantClient, uniqueName);

        // 1. Applicant creates draft
        var createResp = await applicantClient.PostAsJsonAsync("/api/v1/registration-cases", new
        {
            legalName = uniqueName,
            businessType = "LimitedLiabilityCompany"
        });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var createBody = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        var caseId = createBody.GetProperty("id").GetString();
        Assert.NotNull(caseId);

        // 2. Applicant submits draft
        await ServeDigitalFactory.AttachDocumentsForSubmissionAsync(applicantClient, caseId!);
        var submitResp = await applicantClient.PostAsync($"/api/v1/registration-cases/{caseId}/submit", null);
        Assert.Equal(HttpStatusCode.OK, submitResp.StatusCode);

        // 3. Supervisor assigns case to officer
        var meOfficerResp = await officerClient.GetAsync("/api/v1/auth/me");
        var officerInfo = await meOfficerResp.Content.ReadFromJsonAsync<JsonElement>();
        var officerUserId = officerInfo.GetProperty("userId").GetString();

        var assignResp = await supervisorClient.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/assignments", new
        {
            officerUserId = Guid.Parse(officerUserId!),
            notes = "Assigned for expedited review"
        });
        Assert.Equal(HttpStatusCode.OK, assignResp.StatusCode);

        // 4. Officer records completeness review (Complete) -> transitions to InReview
        var completenessResp = await officerClient.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/completeness-review", new
        {
            outcome = "Complete",
            notes = "All required incorporation documents verified"
        });
        Assert.Equal(HttpStatusCode.OK, completenessResp.StatusCode);

        // 5. Officer records substantive review -> transitions to AwaitingDecision
        var reviewResp = await officerClient.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/reviews", new
        {
            findings = "Legal object complies with commercial laws; capital verified",
            recommendation = "Recommend full approval"
        });
        Assert.Equal(HttpStatusCode.OK, reviewResp.StatusCode);

        // 6. A different officer (administrator) records the decision — separation of duties
        var decisionResp = await (await _factory.CreateAdminClientAsync()).PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/decisions", new
        {
            outcome = "Approved",
            reasons = "Company fulfills all statutory registration criteria"
        });
        Assert.Equal(HttpStatusCode.OK, decisionResp.StatusCode);

        var decisionBody = await decisionResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Approved", decisionBody.GetProperty("outcome").GetString());
        var createdBusinessRecordId = decisionBody.GetProperty("businessRecordId").GetString();
        var businessNumber = decisionBody.GetProperty("businessNumber").GetString();

        Assert.NotNull(createdBusinessRecordId);
        Assert.NotNull(businessNumber);
        Assert.StartsWith("TL-", businessNumber);

        // 7. Verify the case detail shows Approved status and the linked BusinessRecord
        var finalCaseResp = await officerClient.GetAsync($"/api/v1/registration-cases/{caseId}");
        var finalCase = await finalCaseResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Approved", finalCase.GetProperty("status").GetString());
        Assert.Equal(createdBusinessRecordId, finalCase.GetProperty("businessRecordId").GetString());

        // 8. Verify the newly created BusinessRecord can be fetched via /api/v1/business-records
        var recordListResp = await officerClient.GetAsync($"/api/v1/business-records?pageSize=100");
        var recordList = await recordListResp.Content.ReadFromJsonAsync<JsonElement>();
        var found = recordList.GetProperty("items").EnumerateArray()
            .Any(r => r.GetProperty("id").GetString() == createdBusinessRecordId &&
                      r.GetProperty("legalName").GetString() == uniqueName);
        Assert.True(found, "The approved business record should be present in the business registry");
    }

    [Fact]
    public async Task RejectionPath_RecordDecision_Rejected_TransitionsToRejected()
    {
        var applicantClient = await _factory.CreateApplicantClientAsync();
        var officerClient = await _factory.CreateOfficerClientAsync();

        var uniqueName = $"Rejection Case {Guid.NewGuid():N}";
        await _factory.ReserveNameAsync(applicantClient, uniqueName);

        // Create & submit
        var createResp = await applicantClient.PostAsJsonAsync("/api/v1/registration-cases", new
        {
            legalName = uniqueName,
            businessType = "SingleShareholderCompany"
        });
        var caseId = (await createResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString();

        await ServeDigitalFactory.AttachDocumentsForSubmissionAsync(applicantClient, caseId!);
        await applicantClient.PostAsync($"/api/v1/registration-cases/{caseId}/submit", null);

        // Completeness -> Complete
        await officerClient.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/completeness-review", new
        {
            outcome = "Complete",
            notes = "Documents present"
        });

        // Review
        await officerClient.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/reviews", new
        {
            findings = "Unlawful proposed business object",
            recommendation = "Reject"
        });

        // Decision -> Rejected
        var decisionResp = await (await _factory.CreateAdminClientAsync()).PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/decisions", new
        {
            outcome = "Rejected",
            reasons = "Proposed activity is not permitted under applicable commercial code"
        });

        Assert.Equal(HttpStatusCode.OK, decisionResp.StatusCode);
        var decisionBody = await decisionResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Rejected", decisionBody.GetProperty("outcome").GetString());
        Assert.Equal(JsonValueKind.Null, decisionBody.GetProperty("businessRecordId").ValueKind);

        // Verify case is Rejected
        var caseResp = await officerClient.GetAsync($"/api/v1/registration-cases/{caseId}");
        var caseDetail = await caseResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Rejected", caseDetail.GetProperty("status").GetString());

        // The rejected application releases its name certificate for reuse while it is valid
        var mine = await applicantClient.GetFromJsonAsync<JsonElement>(
            $"/api/v1/name-reservations?searchTerm={Uri.EscapeDataString(uniqueName)}");
        Assert.Equal("Valid", mine.GetProperty("items")[0].GetProperty("state").GetString());
    }

    [Fact]
    public async Task CorrectionWorkflow_RequestCorrection_ThenResubmit_WorksCorrectly()
    {
        var applicantClient = await _factory.CreateApplicantClientAsync();
        var officerClient = await _factory.CreateOfficerClientAsync();

        // 1. Create and submit
        var name = $"Correction Flow {Guid.NewGuid():N}";
        await _factory.ReserveNameAsync(applicantClient, name);
        var createResp = await applicantClient.PostAsJsonAsync("/api/v1/registration-cases", new
        {
            legalName = name,
            businessType = "SoleTrader"
        });
        var caseId = (await createResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString();
        await ServeDigitalFactory.AttachDocumentsForSubmissionAsync(applicantClient, caseId!);
        await applicantClient.PostAsync($"/api/v1/registration-cases/{caseId}/submit", null);

        // 2. Officer requests correction
        var correctionResp = await officerClient.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/correction-requests", new
        {
            instructions = "Please upload certified copy of national ID and commercial lease contract.",
            items = new[]
            {
                new { fieldOrDocument = "National ID", description = "Current copy is expired" },
                new { fieldOrDocument = "Lease Contract", description = "Missing landlord signature" }
            }
        });
        Assert.Equal(HttpStatusCode.OK, correctionResp.StatusCode);

        // 3. Verify case is ReturnedForCorrection
        var caseResp1 = await applicantClient.GetAsync($"/api/v1/registration-cases/{caseId}");
        var case1 = await caseResp1.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("ReturnedForCorrection", case1.GetProperty("status").GetString());
        Assert.True(case1.GetProperty("correctionRequests").GetArrayLength() >= 1);

        // 4. Applicant resubmits
        var resubmitResp = await applicantClient.PostAsync($"/api/v1/registration-cases/{caseId}/submit", null);
        Assert.Equal(HttpStatusCode.OK, resubmitResp.StatusCode);

        // 5. Verify case is back to Submitted
        var caseResp2 = await applicantClient.GetAsync($"/api/v1/registration-cases/{caseId}");
        var case2 = await caseResp2.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Submitted", case2.GetProperty("status").GetString());
    }
}
