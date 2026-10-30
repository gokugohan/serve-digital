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

    private object Application(string legalName, bool withActivities = true, bool withPeople = true) => new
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
        },
        address = new { municipality = "Dili", administrativePost = "Nain Feto", suco = "Bemori", streetAddress = "Rua de Bemori 12" },
        activities = withActivities
            ? new[] { new { economicActivityId = Restaurant, isPrimary = true } }
            : [],
        people = withPeople
            ? new[]
            {
                new { fullName = "Maria Soares", identificationNumber = "1234567890", role = "Owner", nationality = "Timorese", capitalContribution = 6000m },
                new { fullName = "João Belo", identificationNumber = "2234567890", role = "Partner", nationality = "Timorese", capitalContribution = 4000m },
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
