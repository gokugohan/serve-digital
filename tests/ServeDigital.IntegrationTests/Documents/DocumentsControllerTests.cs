using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ServeDigital.Application.Documents.Commands.GenerateProvisionalCertificate;
using ServeDigital.Application.Documents.Commands.UploadDocument;
using ServeDigital.Application.Documents.Queries.GetDocumentById;
using ServeDigital.Application.Documents.Queries.GetDocuments;
using Xunit;

namespace ServeDigital.IntegrationTests.Documents;

public class DocumentsControllerTests : IClassFixture<ServeDigitalFactory>
{
    private readonly ServeDigitalFactory _factory;

    public DocumentsControllerTests(ServeDigitalFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task UploadDocument_WhenUnauthenticated_Returns401()
    {
        var client = _factory.CreateClient();

        using var content = new MultipartFormDataContent();
        using var fileContent = new ByteArrayContent(Encoding.UTF8.GetBytes("sample content"));
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        content.Add(fileContent, "File", "sample.pdf");
        content.Add(new StringContent("Sample Title"), "Title");
        content.Add(new StringContent("Identification"), "DocumentType");

        var response = await client.PostAsync("/api/v1/documents", content);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task UploadDocument_WithDisallowedExtension_Returns400()
    {
        var client = await _factory.CreateOfficerClientAsync();

        using var content = new MultipartFormDataContent();
        using var fileContent = new ByteArrayContent(Encoding.UTF8.GetBytes("<script>alert(1)</script>"));
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("text/html");
        content.Add(fileContent, "File", "malicious.html");
        content.Add(new StringContent("Invalid Ext"), "Title");
        content.Add(new StringContent("Other"), "DocumentType");

        var response = await client.PostAsync("/api/v1/documents", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UploadDocument_AsOfficer_Returns201AndStoresFile()
    {
        var client = await _factory.CreateOfficerClientAsync();

        var textContent = "Official Verification Document Content";
        using var content = new MultipartFormDataContent();
        using var fileContent = new ByteArrayContent(Encoding.UTF8.GetBytes(textContent));
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
        content.Add(fileContent, "File", "verification.txt");
        content.Add(new StringContent("Verification Document"), "Title");
        content.Add(new StringContent("ProofOfAddress"), "DocumentType");
        content.Add(new StringContent("Test address proof"), "Description");

        var response = await client.PostAsync("/api/v1/documents", content);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<UploadDocumentResult>();
        Assert.NotNull(result);
        Assert.NotEqual(Guid.Empty, result.DocumentId);
        Assert.Equal(1, result.VersionNumber);
        Assert.Equal("verification.txt", result.FileName);
        Assert.False(string.IsNullOrWhiteSpace(result.Sha256Checksum));

        // Verify retrieval via GET /api/v1/documents/{id}
        var getResponse = await client.GetAsync($"/api/v1/documents/{result.DocumentId}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var detail = await getResponse.Content.ReadFromJsonAsync<DocumentDetailDto>();
        Assert.NotNull(detail);
        Assert.Equal("Verification Document", detail.Title);
        Assert.Single(detail.Versions);
        Assert.Equal(1, detail.Versions[0].VersionNumber);

        // Verify download via GET /api/v1/documents/{id}/download
        var downloadResponse = await client.GetAsync($"/api/v1/documents/{result.DocumentId}/download");
        Assert.Equal(HttpStatusCode.OK, downloadResponse.StatusCode);
        var downloadedBytes = await downloadResponse.Content.ReadAsByteArrayAsync();
        Assert.Equal(textContent, Encoding.UTF8.GetString(downloadedBytes));
    }

    [Fact]
    public async Task GetDocuments_Returns200WithList()
    {
        var client = await _factory.CreateOfficerClientAsync();

        var response = await client.GetAsync("/api/v1/documents?page=1&pageSize=10");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<GetDocumentsResult>();
        Assert.NotNull(result);
        Assert.True(result.TotalCount >= 0);
    }

    [Fact]
    public async Task GenerateProvisionalCertificate_ForApprovedCase_Returns200WithDisclaimer()
    {
        var officerClient = await _factory.CreateOfficerClientAsync();

        var supervisorClient = await _factory.CreateSupervisorClientAsync();

        // 1. Create a case for a reserved name
        var name = $"Provisional Test Ltd {Guid.NewGuid():N}";
        await _factory.ReserveNameAsync(officerClient, name);
        var createResponse = await officerClient.PostAsJsonAsync("/api/v1/registration-cases", new
        {
            legalName = name,
            businessType = "LimitedLiabilityCompany"
        });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        using var createDoc = JsonDocument.Parse(await createResponse.Content.ReadAsStringAsync());
        var caseId = createDoc.RootElement.GetProperty("id").GetGuid();

        // 2. Submit case
        await ServeDigitalFactory.AttachDocumentsForSubmissionAsync(officerClient, caseId.ToString());
        var submitResponse = await officerClient.PostAsync($"/api/v1/registration-cases/{caseId}/submit", null);
        Assert.Equal(HttpStatusCode.OK, submitResponse.StatusCode);

        // 3. Supervisor assigns case
        var meOfficerResp = await officerClient.GetAsync("/api/v1/auth/me");
        var officerInfo = await meOfficerResp.Content.ReadFromJsonAsync<JsonElement>();
        var officerUserId = officerInfo.GetProperty("userId").GetString();

        var assignResp = await supervisorClient.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/assignments", new
        {
            officerUserId = Guid.Parse(officerUserId!),
            notes = "Assigned for review"
        });
        Assert.Equal(HttpStatusCode.OK, assignResp.StatusCode);

        // 4. Completeness review (transitions to InReview)
        var compResp = await officerClient.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/completeness-review", new
        {
            outcome = "Complete",
            notes = "Documents are verified"
        });
        Assert.Equal(HttpStatusCode.OK, compResp.StatusCode);

        // 5. Record review (transitions to AwaitingDecision)
        var revResp = await officerClient.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/reviews", new
        {
            findings = "Eligible for registration",
            recommendation = "Approve"
        });
        Assert.Equal(HttpStatusCode.OK, revResp.StatusCode);

        // 5. Record decision -> Approved
        var decisionResponse = await (await _factory.CreateAdminClientAsync()).PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/decisions", new
        {
            outcome = "Approved",
            reasons = "All legal criteria satisfied"
        });
        Assert.Equal(HttpStatusCode.OK, decisionResponse.StatusCode);

        // 6. Generate provisional document
        var genResponse = await officerClient.PostAsync($"/api/v1/documents/cases/{caseId}/generate-provisional", null);
        Assert.Equal(HttpStatusCode.OK, genResponse.StatusCode);

        var genResult = await genResponse.Content.ReadFromJsonAsync<GenerateProvisionalCertificateResult>();
        Assert.NotNull(genResult);
        Assert.NotEqual(Guid.Empty, genResult.DocumentId);

        // 7. Download and verify the generated text contains the mandatory disclaimer
        var downloadResponse = await officerClient.GetAsync($"/api/v1/documents/{genResult.DocumentId}/download");
        Assert.Equal(HttpStatusCode.OK, downloadResponse.StatusCode);
        var text = await downloadResponse.Content.ReadAsStringAsync();

        Assert.Contains("NON-OFFICIAL", text);
        Assert.Contains("PROVISIONAL", text);
        Assert.Contains("NAO CONSTITUI CERTIDAO OFICIAL DEFINITIVA", text);
    }
}
