using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ServeDigital.Domain.Registry;
using Xunit;

namespace ServeDigital.IntegrationTests.Cases;

/// <summary>Officers capture complete applications for applicants who come to a SERVE office.</summary>
public class CounterIntakeTests : IClassFixture<ServeDigitalFactory>
{
    private readonly ServeDigitalFactory _factory;

    public CounterIntakeTests(ServeDigitalFactory factory)
    {
        _factory = factory;
    }

    private Guid Restaurant => _factory.ActivityIdAsync("5611").GetAwaiter().GetResult();

    /// <summary>A Lda application with everything SERVE_F_1-3 asks for.</summary>
    private object Application(string legalName, bool withActivities = true, bool withPeople = true, string civilStatus = "Married") => new
    {
        legalName,
        businessType = "LimitedLiabilityCompany",
        applicant = new
        {
            fullName = "Maria Soares",
            identificationType = "NationalId",
            identificationNumber = "1234567890",
            phoneNumber = "+670 7700 0000",
            email = (string?)null,
            capacity = "Owner",
            nationality = "Timorese",
            dateOfBirth = "1985-04-12",
            residentialAddress = "Bairro Pite, Dili",
            preferredLanguage = "Tetum",
        },
        business = new
        {
            origin = "National",
            phoneNumber = "+670 331 0000",
            email = "kafe@example.tl",
            objectClauseArticle = "4",
        },
        address = new { municipality = "Dili", administrativePost = "Nain Feto", suco = "Bemori", streetAddress = "Rua de Bemori 12" },
        activities = withActivities
            ? new[] { new { economicActivityId = Restaurant, isPrimary = true } }
            : [],
        people = withPeople
            ? new[]
            {
                new
                {
                    fullName = "Maria Soares", identificationNumber = "1234567890", role = "Owner", nationality = "Timorese",
                    capitalContribution = (decimal?)6000m, identificationType = "NationalId", civilStatus, personalTaxIdentificationNumber = (string?)"P-778899",
                },
                new
                {
                    fullName = "João Belo", identificationNumber = "2234567890", role = "Partner", nationality = "Timorese",
                    capitalContribution = (decimal?)4000m, identificationType = "Passport", civilStatus = "Single", personalTaxIdentificationNumber = (string?)null,
                },
            }
            : [],
        shareCapital = 10000m,
    };

    [Fact]
    public async Task Intake_AsApplicant_Returns403()
    {
        var applicant = await _factory.CreateApplicantClientAsync();

        var response = await applicant.PostAsJsonAsync("/api/v1/registration-cases/intake", Application("Not Allowed Lda"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Intake_WithInvalidCapacity_Returns400()
    {
        var officer = await _factory.CreateOfficerClientAsync();

        var response = await officer.PostAsJsonAsync("/api/v1/registration-cases/intake", new
        {
            legalName = "Bad Capacity Lda",
            businessType = "LimitedLiabilityCompany",
            applicant = new
            {
                fullName = "Maria Soares",
                identificationType = "NationalId",
                identificationNumber = "1234567890",
                phoneNumber = "+670 7700 0000",
                capacity = "Landlord",
            },
            address = new { municipality = "Dili", streetAddress = "Rua de Bemori 12" },
            activities = Array.Empty<object>(),
            people = Array.Empty<object>(),
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CounterApplication_FullLifecycle_CarriesDetailsOntoBusinessRecord()
    {
        var officer = await _factory.CreateOfficerClientAsync();
        var name = $"Kafe Timor {Guid.NewGuid():N}";
        await _factory.ReserveNameAsync(officer, name);

        // 1. Capture without activities/people: saved as a draft, but cannot be submitted yet
        var create = await officer.PostAsJsonAsync("/api/v1/registration-cases/intake",
            Application(name, withActivities: false, withPeople: false));
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var caseId = (await create.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString();

        var draft = await officer.GetFromJsonAsync<JsonElement>($"/api/v1/registration-cases/{caseId}");
        Assert.Equal("Counter", draft.GetProperty("intakeChannel").GetString());
        Assert.Equal("Maria Soares", draft.GetProperty("application").GetProperty("applicant").GetProperty("fullName").GetString());
        Assert.True(draft.GetProperty("application").GetProperty("missing").GetArrayLength() >= 2);

        var earlySubmit = await officer.PostAsync($"/api/v1/registration-cases/{caseId}/submit", null);
        Assert.Equal(HttpStatusCode.BadRequest, earlySubmit.StatusCode);

        // 2. Complete the application; it still needs SERVE's required documents
        var update = await officer.PutAsJsonAsync($"/api/v1/registration-cases/{caseId}/application", Application(name));
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        var noDocuments = await officer.PostAsync($"/api/v1/registration-cases/{caseId}/submit", null);
        Assert.Equal(HttpStatusCode.BadRequest, noDocuments.StatusCode);
        Assert.Contains("articles of association", await noDocuments.Content.ReadAsStringAsync());

        var checklist = await officer.GetFromJsonAsync<JsonElement>($"/api/v1/registration-cases/{caseId}/document-checklist");
        Assert.True(checklist.GetProperty("applies").GetBoolean());
        Assert.Contains(checklist.GetProperty("missingRequired").EnumerateArray(), m => m.GetString() == "ShareCapital");

        await ServeDigitalFactory.AttachRequiredDocumentsAsync(officer, caseId!, BusinessType.LimitedLiabilityCompany);
        checklist = await officer.GetFromJsonAsync<JsonElement>($"/api/v1/registration-cases/{caseId}/document-checklist");
        Assert.Equal(0, checklist.GetProperty("missingRequired").GetArrayLength());
        (await officer.PostAsync($"/api/v1/registration-cases/{caseId}/submit", null)).EnsureSuccessStatusCode();

        // 3. Process and approve
        (await officer.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/completeness-review",
            new { outcome = "Complete", notes = "All present" })).EnsureSuccessStatusCode();
        (await officer.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/reviews",
            new { findings = "Meets requirements", recommendation = "Approve" })).EnsureSuccessStatusCode();
        (await (await _factory.CreateAdminClientAsync()).PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/decisions",
            new { outcome = "Approved", reasons = "Compliant" })).EnsureSuccessStatusCode();

        // 4. The business record carries the address, activity and owner
        var approved = await officer.GetFromJsonAsync<JsonElement>($"/api/v1/registration-cases/{caseId}");
        var recordId = approved.GetProperty("businessRecordId").GetString();
        var record = await officer.GetFromJsonAsync<JsonElement>($"/api/v1/business-records/{recordId}");
        var activities = await officer.GetFromJsonAsync<JsonElement>($"/api/v1/business-records/{recordId}/activities");
        var reps = await officer.GetFromJsonAsync<JsonElement>($"/api/v1/business-records/{recordId}/representatives");

        Assert.Equal("Dili", record.GetProperty("registeredAddress").GetProperty("municipality").GetString());
        var activity = Assert.Single(activities.EnumerateArray());
        Assert.Equal("5611", activity.GetProperty("activityCode").GetString());
        Assert.True(activity.GetProperty("isPrimary").GetBoolean());
        Assert.Equal(10000m, record.GetProperty("shareCapital").GetDecimal());
        var rep = Assert.Single(reps.EnumerateArray(), r => r.GetProperty("fullName").GetString() == "Maria Soares");
        Assert.Equal("Owner", rep.GetProperty("role").GetString());
        Assert.Equal(6000m, rep.GetProperty("capitalContribution").GetDecimal());

        // 5. ...and the SERVE_F_1-3 particulars
        Assert.Equal("NationalId", rep.GetProperty("identificationType").GetString());
        Assert.Equal("Married", rep.GetProperty("civilStatus").GetString());
        Assert.Equal("P-778899", rep.GetProperty("personalTaxIdentificationNumber").GetString());
        Assert.Equal("Timorese", rep.GetProperty("nationality").GetString());
        Assert.Equal(JsonValueKind.Null, rep.GetProperty("notes").ValueKind);
        Assert.Equal("National", record.GetProperty("origin").GetString());
        Assert.Equal("kafe@example.tl", record.GetProperty("contactEmail").GetString());
        var applicant = approved.GetProperty("application").GetProperty("applicant");
        Assert.Equal("1985-04-12", applicant.GetProperty("dateOfBirth").GetString());
        Assert.Equal("Tetum", applicant.GetProperty("preferredLanguage").GetString());
        Assert.Equal("4", approved.GetProperty("application").GetProperty("business").GetProperty("objectClauseArticle").GetString());
    }

    [Fact]
    public async Task Intake_WithInvalidCivilStatus_Returns400()
    {
        var officer = await _factory.CreateOfficerClientAsync();

        var response = await officer.PostAsJsonAsync("/api/v1/registration-cases/intake", Application("Bad Civil Lda", civilStatus: "Engaged"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("civil status", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task ApplicationForm_IsAPrintableServeF13_ForStaffOnly()
    {
        var officer = await _factory.CreateOfficerClientAsync();
        var create = await officer.PostAsJsonAsync("/api/v1/registration-cases/intake", Application($"Formulariu {Guid.NewGuid():N}"));
        var caseId = (await create.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString();

        var form = await officer.GetAsync($"/api/v1/registration-cases/{caseId}/application-form");

        Assert.Equal(HttpStatusCode.OK, form.StatusCode);
        Assert.Equal("application/pdf", form.Content.Headers.ContentType?.MediaType);
        var pdf = await form.Content.ReadAsByteArrayAsync();
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(pdf, 0, 4));
        if (Environment.GetEnvironmentVariable("SERVE_CERTIFICATE_SAMPLES") is { Length: > 0 } dir)
            await File.WriteAllBytesAsync(Path.Combine(dir, "application-form.pdf"), pdf);

        var applicant = await _factory.CreateApplicantClientAsync();
        var denied = await applicant.GetAsync($"/api/v1/registration-cases/{caseId}/application-form");
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
    }

    [Fact]
    public async Task UpdateApplication_AfterSubmission_Returns400()
    {
        var officer = await _factory.CreateOfficerClientAsync();
        var name = $"Locked {Guid.NewGuid():N}";
        await _factory.ReserveNameAsync(officer, name);
        var create = await officer.PostAsJsonAsync("/api/v1/registration-cases/intake", Application(name));
        var caseId = (await create.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString();
        await ServeDigitalFactory.AttachRequiredDocumentsAsync(officer, caseId!, BusinessType.LimitedLiabilityCompany);
        (await officer.PostAsync($"/api/v1/registration-cases/{caseId}/submit", null)).EnsureSuccessStatusCode();

        var update = await officer.PutAsJsonAsync($"/api/v1/registration-cases/{caseId}/application", Application(name + " B"));

        Assert.Equal(HttpStatusCode.BadRequest, update.StatusCode);
    }
}
