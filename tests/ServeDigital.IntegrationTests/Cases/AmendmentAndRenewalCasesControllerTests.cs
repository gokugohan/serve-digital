using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace ServeDigital.IntegrationTests.Cases;

public class AmendmentAndRenewalCasesControllerTests : IClassFixture<ServeDigitalFactory>
{
    private readonly ServeDigitalFactory _factory;

    public AmendmentAndRenewalCasesControllerTests(ServeDigitalFactory factory)
    {
        _factory = factory;
    }

    /// <summary>A new name with the certificate (CAF) a change of name needs.</summary>
    private async Task<string> ReservedNameAsync(HttpClient requester, string prefix)
    {
        var name = $"{prefix} {Guid.NewGuid():N}";
        await _factory.ReserveNameAsync(requester, name);
        return name;
    }

    private async Task<string> CreateActiveBusinessRecordAsync(HttpClient officerClient, string legalName, string businessType = "LimitedLiabilityCompany")
    {
        // 1. Create Draft BusinessRecord
        var createResp = await officerClient.PostAsJsonAsync("/api/v1/business-records", new
        {
            legalName,
            businessType
        });
        createResp.EnsureSuccessStatusCode();
        var recordId = (await createResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;

        // 2. Activate it
        (await _factory.CommenceAsync(officerClient, recordId)).EnsureSuccessStatusCode();

        return recordId;
    }

    [Fact]
    public async Task CreateAmendmentCase_WhenBusinessInDraftStatus_ReturnsBadRequest()
    {
        var officerClient = await _factory.CreateOfficerClientAsync();
        // These businesses are created directly by an officer, so no applicant owns them;
        // the amendment or renewal is filed by staff on the owner's behalf (counter service).
        var filingClient = officerClient;

        // Create draft record
        var createResp = await officerClient.PostAsJsonAsync("/api/v1/business-records", new
        {
            legalName = $"Draft Business {Guid.NewGuid():N}",
            businessType = "LimitedLiabilityCompany"
        });
        var recordId = (await createResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;

        // Try to create amendment case for draft business
        var amendmentResp = await filingClient.PostAsJsonAsync("/api/v1/registration-cases/amendments", new
        {
            businessRecordId = recordId,
            legalName = "New Proposed Name Lda",
            businessType = "LimitedLiabilityCompany",
            changeReason = "Changing corporate structure"
        });

        Assert.Equal(HttpStatusCode.BadRequest, amendmentResp.StatusCode);
    }

    [Fact]
    public async Task CreateAmendmentCase_FiledByStaff_Returns201WithDraftCase()
    {
        var officerClient = await _factory.CreateOfficerClientAsync();
        // These businesses are created directly by an officer, so no applicant owns them;
        // the amendment or renewal is filed by staff on the owner's behalf (counter service).
        var filingClient = officerClient;

        var originalName = $"Active Business {Guid.NewGuid():N}";
        var recordId = await CreateActiveBusinessRecordAsync(officerClient, originalName);

        var amendmentResp = await filingClient.PostAsJsonAsync("/api/v1/registration-cases/amendments", new
        {
            businessRecordId = recordId,
            legalName = await ReservedNameAsync(filingClient, "Amended Name"),
            businessType = "ForeignBranch",
            changeReason = "Expansion and reincorporation"
        });

        Assert.Equal(HttpStatusCode.Created, amendmentResp.StatusCode);
        var body = await amendmentResp.Content.ReadFromJsonAsync<JsonElement>();
        var caseId = body.GetProperty("id").GetString()!;

        // Verify case is Draft and linked to businessRecordId
        var caseResp = await filingClient.GetAsync($"/api/v1/registration-cases/{caseId}");
        Assert.Equal(HttpStatusCode.OK, caseResp.StatusCode);
        var caseDetail = await caseResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Draft", caseDetail.GetProperty("status").GetString());
        Assert.Equal("Amendment", caseDetail.GetProperty("caseType").GetString());
        Assert.Equal(recordId, caseDetail.GetProperty("businessRecordId").GetString());
    }

    [Fact]
    public async Task CreateAmendmentCase_WhenAnotherCaseInFlight_ReturnsBadRequest()
    {
        var officerClient = await _factory.CreateOfficerClientAsync();
        // These businesses are created directly by an officer, so no applicant owns them;
        // the amendment or renewal is filed by staff on the owner's behalf (counter service).
        var filingClient = officerClient;

        var recordId = await CreateActiveBusinessRecordAsync(officerClient, $"Concurrent Test {Guid.NewGuid():N}");

        // First amendment case
        var firstResp = await filingClient.PostAsJsonAsync("/api/v1/registration-cases/amendments", new
        {
            businessRecordId = recordId,
            legalName = await ReservedNameAsync(filingClient, "First Amend"),
            businessType = "LimitedLiabilityCompany",
            changeReason = "First amendment"
        });
        Assert.Equal(HttpStatusCode.Created, firstResp.StatusCode);

        // Second amendment case (should fail because first case is in Draft / active)
        var secondResp = await filingClient.PostAsJsonAsync("/api/v1/registration-cases/amendments", new
        {
            businessRecordId = recordId,
            legalName = $"Second Amend {Guid.NewGuid():N}",
            businessType = "LimitedLiabilityCompany",
            changeReason = "Second amendment"
        });

        Assert.Equal(HttpStatusCode.BadRequest, secondResp.StatusCode);
        var error = (await secondResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("error").GetString();
        Assert.Contains("already in progress", error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task FullAmendmentLifecycle_ApprovalUpdatesBusinessRecord()
    {
        var officerClient = await _factory.CreateOfficerClientAsync();
        // These businesses are created directly by an officer, so no applicant owns them;
        // the amendment or renewal is filed by staff on the owner's behalf (counter service).
        var filingClient = officerClient;

        var originalName = $"Original Company {Guid.NewGuid():N}";
        var recordId = await CreateActiveBusinessRecordAsync(officerClient, originalName, "LimitedLiabilityCompany");

        var updatedName = await ReservedNameAsync(filingClient, "Updated Corporation");

        // 1. Create amendment case
        var createResp = await filingClient.PostAsJsonAsync("/api/v1/registration-cases/amendments", new
        {
            businessRecordId = recordId,
            legalName = updatedName,
            businessType = "ForeignBranch",
            changeReason = "IPO Preparation and Capital Expansion"
        });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var caseId = (await createResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;

        // 2. Submit case, which needs at least one supporting document
        var noDocuments = await filingClient.PostAsync($"/api/v1/registration-cases/{caseId}/submit", null);
        Assert.Equal(HttpStatusCode.BadRequest, noDocuments.StatusCode);
        await ServeDigitalFactory.AttachDocumentsForSubmissionAsync(filingClient, caseId);
        var submitResp = await filingClient.PostAsync($"/api/v1/registration-cases/{caseId}/submit", null);
        Assert.Equal(HttpStatusCode.OK, submitResp.StatusCode);

        // 3. Completeness review
        var compResp = await officerClient.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/completeness-review", new
        {
            outcome = "Complete",
            notes = "Amendment articles and shareholder minutes verified."
        });
        Assert.Equal(HttpStatusCode.OK, compResp.StatusCode);

        // 4. Substantive review
        var revResp = await officerClient.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/reviews", new
        {
            findings = "Statutory amendment meets all legal criteria under Commercial Code.",
            recommendation = "Approve"
        });
        Assert.Equal(HttpStatusCode.OK, revResp.StatusCode);

        // 5. Decision: Approved
        var decisionResp = await (await _factory.CreateAdminClientAsync()).PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/decisions", new
        {
            outcome = "Approved",
            reasons = "All amendment filings in statutory compliance."
        });
        Assert.Equal(HttpStatusCode.OK, decisionResp.StatusCode);

        // 6. Verify BusinessRecord was transactionally updated
        var getRecordResp = await officerClient.GetAsync($"/api/v1/business-records/{recordId}");
        Assert.Equal(HttpStatusCode.OK, getRecordResp.StatusCode);
        var record = await getRecordResp.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(updatedName, record.GetProperty("legalName").GetString());
        Assert.Equal("ForeignBranch", record.GetProperty("businessType").GetString());

        // Check history contains LegalName and BusinessType entries
        var history = record.GetProperty("history").EnumerateArray().ToList();
        Assert.Contains(history, h => h.GetProperty("fieldName").GetString() == "LegalName" &&
                                      h.GetProperty("newValue").GetString() == updatedName);
        Assert.Contains(history, h => h.GetProperty("fieldName").GetString() == "BusinessType" &&
                                      h.GetProperty("newValue").GetString() == "ForeignBranch");
    }

    [Fact]
    public async Task FullRenewalLifecycle_ApprovalExtendsExpirationDate()
    {
        var officerClient = await _factory.CreateOfficerClientAsync();
        // These businesses are created directly by an officer, so no applicant owns them;
        // the amendment or renewal is filed by staff on the owner's behalf (counter service).
        var filingClient = officerClient;

        var recordId = await CreateActiveBusinessRecordAsync(officerClient, $"Renewal Target {Guid.NewGuid():N}");

        // Check initial record has null expiration
        var initialRecordResp = await officerClient.GetAsync($"/api/v1/business-records/{recordId}");
        var initialRecord = await initialRecordResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Null, initialRecord.GetProperty("expirationDateUtc").ValueKind);

        // 1. Create renewal case
        var createResp = await filingClient.PostAsJsonAsync("/api/v1/registration-cases/renewals", new
        {
            businessRecordId = recordId,
            notes = "Annual compliance renewal for year 2026-2027"
        });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var caseId = (await createResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;

        // 2. Submit case, which needs at least one supporting document
        var noDocuments = await filingClient.PostAsync($"/api/v1/registration-cases/{caseId}/submit", null);
        Assert.Equal(HttpStatusCode.BadRequest, noDocuments.StatusCode);
        await ServeDigitalFactory.AttachDocumentsForSubmissionAsync(filingClient, caseId);
        var submitResp = await filingClient.PostAsync($"/api/v1/registration-cases/{caseId}/submit", null);
        Assert.Equal(HttpStatusCode.OK, submitResp.StatusCode);

        // 3. Completeness review
        var compResp = await officerClient.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/completeness-review", new
        {
            outcome = "Complete",
            notes = "Annual fees and tax clearance verified."
        });
        Assert.Equal(HttpStatusCode.OK, compResp.StatusCode);

        // 4. Substantive review
        var revResp = await officerClient.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/reviews", new
        {
            findings = "Renewal prerequisites met.",
            recommendation = "Approve"
        });
        Assert.Equal(HttpStatusCode.OK, revResp.StatusCode);

        // 5. Decision: Approved
        var decisionResp = await (await _factory.CreateAdminClientAsync()).PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/decisions", new
        {
            outcome = "Approved",
            reasons = "Approved renewal for 1-year registration cycle."
        });
        Assert.Equal(HttpStatusCode.OK, decisionResp.StatusCode);

        // 6. Verify BusinessRecord expiration date is populated and > UtcNow
        var updatedRecordResp = await officerClient.GetAsync($"/api/v1/business-records/{recordId}");
        var updatedRecord = await updatedRecordResp.Content.ReadFromJsonAsync<JsonElement>();

        Assert.NotEqual(JsonValueKind.Null, updatedRecord.GetProperty("expirationDateUtc").ValueKind);
        Assert.NotEqual(JsonValueKind.Null, updatedRecord.GetProperty("lastRenewedAtUtc").ValueKind);

        var expiryStr = updatedRecord.GetProperty("expirationDateUtc").GetString()!;
        var expiry = DateTime.Parse(expiryStr);
        Assert.True(expiry > DateTime.UtcNow.AddMonths(11), "Expiration date should be extended at least ~1 year");

        var history = updatedRecord.GetProperty("history").EnumerateArray().ToList();
        Assert.Contains(history, h => h.GetProperty("fieldName").GetString() == "Renewal");
    }
}
