using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using ServeDigital.Domain.Registry;
using Xunit;

namespace ServeDigital.IntegrationTests.BusinessRecords;

/// <summary>
/// Registration certificates, endorsements and activity authorizations issued as PDF and archived on the
/// business. Set SERVE_CERTIFICATE_SAMPLES to a folder to keep the generated PDFs for a visual check.
/// </summary>
public class CertificateTests : IClassFixture<ServeDigitalFactory>
{
    private readonly ServeDigitalFactory _factory;

    public CertificateTests(ServeDigitalFactory factory)
    {
        _factory = factory;
    }

    [Theory]
    [InlineData(BusinessType.LimitedLiabilityCompany)]
    [InlineData(BusinessType.SoleTrader)]
    public async Task RegistrationCertificate_IsIssuedAsAPdf_AndArchivedOnTheBusiness(BusinessType type)
    {
        var officer = await _factory.CreateOfficerClientAsync();
        var businessId = await RegisterAtCounterAsync(officer, type);

        var issued = await officer.PostAsync($"/api/v1/business-records/{businessId}/certificates/registration", null);
        Assert.Equal(HttpStatusCode.OK, issued.StatusCode);
        var documentId = (await issued.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("documentId").GetString()!;

        var pdf = await DownloadAsync(officer, documentId, $"registration-{type}");
        var archive = await officer.GetFromJsonAsync<JsonElement>(
            $"/api/v1/documents?businessRecordId={businessId}&documentType=RegistrationCertificate");

        Assert.StartsWith("%PDF", System.Text.Encoding.ASCII.GetString(pdf, 0, 4));
        Assert.Equal(1, archive.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Certificates_AreIssuedOnlyByStaff_AndCannotBeUploaded()
    {
        var officer = await _factory.CreateOfficerClientAsync();
        var businessId = await RegisterAtCounterAsync(officer, BusinessType.SoleTrader);
        var applicant = await _factory.CreateApplicantClientAsync();

        var byApplicant = await applicant.PostAsync($"/api/v1/business-records/{businessId}/certificates/registration", null);

        using var upload = new MultipartFormDataContent();
        var file = new ByteArrayContent("%PDF-1.4 forged"u8.ToArray());
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        upload.Add(file, "File", "certidao.pdf");
        upload.Add(new StringContent("Certidão"), "Title");
        upload.Add(new StringContent("RegistrationCertificate"), "DocumentType");
        upload.Add(new StringContent(businessId), "BusinessRecordId");
        var uploaded = await officer.PostAsync("/api/v1/documents", upload);

        Assert.Equal(HttpStatusCode.Forbidden, byApplicant.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, uploaded.StatusCode);
    }

    [Fact]
    public async Task Authorization_NeedsClassifiedRisk_AndTakesTheHighestRiskOfTheActivities()
    {
        var officer = await _factory.CreateOfficerClientAsync();
        var admin = await _factory.CreateAdminClientAsync();
        var businessId = await RegisterAtCounterAsync(officer, BusinessType.LimitedLiabilityCompany);
        var restaurant = await _factory.ActivityIdAsync("5611");
        var url = $"/api/v1/business-records/{businessId}/certificates/authorization";

        var unclassified = await officer.PostAsync(url, null);
        try
        {
            (await admin.PutAsJsonAsync($"/api/v1/activities/{restaurant}",
                new { requiresSectorLicence = false, riskLevel = "Medium" })).EnsureSuccessStatusCode();

            var issued = await officer.PostAsync(url, null);

            Assert.Equal(HttpStatusCode.BadRequest, unclassified.StatusCode);
            Assert.Contains("5611", (await unclassified.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("error").GetString());
            Assert.Equal(HttpStatusCode.OK, issued.StatusCode);
            var documentId = (await issued.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("documentId").GetString()!;
            var document = await officer.GetFromJsonAsync<JsonElement>($"/api/v1/documents/{documentId}");
            Assert.Contains("Medium", document.GetProperty("title").GetString());
            await DownloadAsync(officer, documentId, "authorization");
        }
        finally
        {
            await admin.PutAsJsonAsync($"/api/v1/activities/{restaurant}", new { requiresSectorLicence = false, riskLevel = "Unclassified" });
        }
    }

    [Fact]
    public async Task Endorsement_RecordsAnApprovedChange_NumberedInOrderOfApproval()
    {
        var owner = await RegisterApplicantAsync();
        var officer = await _factory.CreateOfficerClientAsync();
        var name = $"Averbamento {Guid.NewGuid():N}";
        await _factory.ReserveNameAsync(owner, name);
        var create = await owner.PostAsJsonAsync("/api/v1/registration-cases", new { legalName = name, businessType = "SoleTrader" });
        var registrationCase = (await create.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
        await ServeDigitalFactory.AttachDocumentsForSubmissionAsync(owner, registrationCase);
        (await owner.PostAsync($"/api/v1/registration-cases/{registrationCase}/submit", null)).EnsureSuccessStatusCode();
        await ApproveAsync(registrationCase);
        var businessId = (await officer.GetFromJsonAsync<JsonElement>($"/api/v1/registration-cases/{registrationCase}"))
            .GetProperty("businessRecordId").GetString()!;
        (await _factory.CommenceAsync(officer, businessId)).EnsureSuccessStatusCode();

        var addition = await owner.PostAsJsonAsync("/api/v1/registration-cases/activity-additions", new
        {
            businessRecordId = businessId,
            activities = new[] { new { economicActivityId = await _factory.ActivityIdAsync("4711"), isPrimary = false } },
        });
        var additionCase = (await addition.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
        await ServeDigitalFactory.AttachDocumentsForSubmissionAsync(owner, additionCase);
        (await owner.PostAsync($"/api/v1/registration-cases/{additionCase}/submit", null)).EnsureSuccessStatusCode();

        var beforeApproval = await officer.PostAsync($"/api/v1/registration-cases/{additionCase}/certificates/endorsement", null);
        await ApproveAsync(additionCase);
        var issued = await officer.PostAsync($"/api/v1/registration-cases/{additionCase}/certificates/endorsement", null);
        var forRegistration = await officer.PostAsync($"/api/v1/registration-cases/{registrationCase}/certificates/endorsement", null);

        Assert.Equal(HttpStatusCode.BadRequest, beforeApproval.StatusCode);
        Assert.Equal(HttpStatusCode.OK, issued.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, forRegistration.StatusCode);
        var documentId = (await issued.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("documentId").GetString()!;
        var document = await officer.GetFromJsonAsync<JsonElement>($"/api/v1/documents/{documentId}");
        Assert.StartsWith("Averbamento n.º 1 ", document.GetProperty("title").GetString());
        await DownloadAsync(officer, documentId, "endorsement");

        // The owner downloads it from their application
        var ownCopy = await owner.GetAsync($"/api/v1/documents/{documentId}/download");
        Assert.Equal(HttpStatusCode.OK, ownCopy.StatusCode);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>A business registered through counter intake with its address, people and capital; returns its ID.</summary>
    private async Task<string> RegisterAtCounterAsync(HttpClient officer, BusinessType type)
    {
        var name = $"Certidão {Guid.NewGuid():N}"[..24];
        await _factory.ReserveNameAsync(officer, name);
        var restaurant = await _factory.ActivityIdAsync("5611");
        var company = type != BusinessType.SoleTrader;
        var people = company
            ? new object[]
            {
                new { fullName = "Maria da Costa Soares", identificationNumber = "1234567890", role = "Owner", nationality = "Timorese", capitalContribution = 6000m },
                new { fullName = "João Belo Ximenes", identificationNumber = "2234567890", role = "Partner", nationality = "Timorese", capitalContribution = 4000m },
                new { fullName = "Ana Gusmão", identificationNumber = "3234567890", role = "Director", nationality = "Timorese", capitalContribution = (decimal?)null },
                new { fullName = "Maria da Costa Soares", identificationNumber = "1234567890", role = "LegalRepresentative", nationality = "Timorese", capitalContribution = (decimal?)null },
            }
            : [new { fullName = "Maria da Costa Soares", identificationNumber = "1234567890", role = "Owner", nationality = "Timorese", capitalContribution = (decimal?)null }];

        var create = await officer.PostAsJsonAsync("/api/v1/registration-cases/intake", new
        {
            legalName = name,
            businessType = type.ToString(),
            applicant = new
            {
                fullName = "Maria da Costa Soares",
                identificationType = "NationalId",
                identificationNumber = "1234567890",
                phoneNumber = "+670 7700 0000",
                email = (string?)null,
                capacity = "Owner",
            },
            address = new { municipality = "Dili", administrativePost = "Nain Feto", suco = "Bemori", streetAddress = "Rua de Bemori 12" },
            activities = new[] { new { economicActivityId = restaurant, isPrimary = true } },
            people,
            shareCapital = company ? 10000m : (decimal?)null,
        });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var caseId = (await create.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
        await ServeDigitalFactory.AttachRequiredDocumentsAsync(officer, caseId, type);
        (await officer.PostAsync($"/api/v1/registration-cases/{caseId}/submit", null)).EnsureSuccessStatusCode();
        await ApproveAsync(caseId);

        return (await officer.GetFromJsonAsync<JsonElement>($"/api/v1/registration-cases/{caseId}"))
            .GetProperty("businessRecordId").GetString()!;
    }

    private async Task ApproveAsync(string caseId)
    {
        var officer = await _factory.CreateOfficerClientAsync();
        (await officer.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/completeness-review",
            new { outcome = "Complete" })).EnsureSuccessStatusCode();
        (await officer.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/reviews",
            new { findings = "OK", recommendation = "Approve" })).EnsureSuccessStatusCode();
        (await (await _factory.CreateAdminClientAsync()).PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/decisions",
            new { outcome = "Approved", reasons = "Compliant" })).EnsureSuccessStatusCode();
    }

    private async Task<byte[]> DownloadAsync(HttpClient client, string documentId, string sampleName)
    {
        var response = await client.GetAsync($"/api/v1/documents/{documentId}/download");
        response.EnsureSuccessStatusCode();
        Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
        var bytes = await response.Content.ReadAsByteArrayAsync();
        if (Environment.GetEnvironmentVariable("SERVE_CERTIFICATE_SAMPLES") is { Length: > 0 } folder)
            await File.WriteAllBytesAsync(Path.Combine(folder, $"{sampleName}.pdf"), bytes);
        return bytes;
    }

    private async Task<HttpClient> RegisterApplicantAsync()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });
        var response = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            displayName = "Certificate Owner",
            email = $"certificate-{Guid.NewGuid():N}@example.tl",
            password = "Certificate1234",
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return client;
    }
}
