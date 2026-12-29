using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace ServeDigital.IntegrationTests.Cases;

/// <summary>Changes of address, share capital and legal form filed by an officer and approved by another.</summary>
public class ChangeOfDetailsTests : IClassFixture<ServeDigitalFactory>
{
    private const string Amendments = "/api/v1/registration-cases/amendments";
    private static readonly object NewAddress = new
    {
        municipality = "Baucau", administrativePost = "Baucau", suco = "Tirilolo", streetAddress = new string('r', 300),
    };
    private readonly ServeDigitalFactory _factory;

    public ChangeOfDetailsTests(ServeDigitalFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task AddressAndCapital_ChangeOnlyOnApproval_AndAreEndorsed()
    {
        var (officer, id, name, people) = await ActiveCompanyAsync();
        var caseId = await CreatedAsync(await officer.PostAsJsonAsync(Amendments, new
        {
            businessRecordId = id, legalName = name, businessType = "LimitedLiabilityCompany", changeReason = "Capital increase",
            newAddress = NewAddress, newShareCapital = 25000.50m,
            newContributions = new[] { new { representativeId = people[0], amount = 20000.50m }, new { representativeId = people[1], amount = 5000m } },
        }));
        var detail = (await GetAsync(officer, $"/api/v1/registration-cases/{caseId}")).GetProperty("application");
        Assert.Equal("Baucau", detail.GetProperty("address").GetProperty("municipality").GetString());
        Assert.Equal(2, detail.GetProperty("contributions").GetArrayLength());

        await ReviewAsync(officer, caseId);
        Assert.Equal(10000m, (await GetAsync(officer, $"/api/v1/business-records/{id}")).GetProperty("shareCapital").GetDecimal());

        await ApproveAsync(caseId);
        var record = await GetAsync(officer, $"/api/v1/business-records/{id}");
        Assert.Equal(25000.50m, record.GetProperty("shareCapital").GetDecimal());
        Assert.Equal("Baucau", record.GetProperty("registeredAddress").GetProperty("municipality").GetString());
        var fields = record.GetProperty("history").EnumerateArray().Select(h => h.GetProperty("fieldName").GetString()).ToList();
        Assert.Contains("CapitalContributions", fields);
        var amounts = (await GetAsync(officer, $"/api/v1/business-records/{id}/representatives")).EnumerateArray()
            .ToDictionary(p => p.GetProperty("id").GetGuid(), p => p.GetProperty("capitalContribution").GetDecimal());
        Assert.Equal(20000.50m, amounts[people[0]]);
        Assert.Equal(5000m, amounts[people[1]]);
        (await officer.PostAsync($"/api/v1/registration-cases/{caseId}/certificates/endorsement", null)).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task CapitalThatBreaksTheRules_OrNoChange_IsRefused()
    {
        var (officer, id, name, people) = await ActiveCompanyAsync();
        Task<HttpResponseMessage> File(string type, decimal? capital, params (Guid Person, decimal Amount)[] parts) =>
            officer.PostAsJsonAsync(Amendments, new
            {
                businessRecordId = id, legalName = name, businessType = type, changeReason = "x", newShareCapital = capital,
                newContributions = parts.Select(p => new { representativeId = p.Person, amount = p.Amount }),
            });

        HttpResponseMessage[] refused =
        [
            await File("LimitedLiabilityCompany", null),                                              // nothing changes
            await File("LimitedLiabilityCompany", 10000, (people[0], 6000), (people[1], 4000)),        // nor here
            await File("LimitedLiabilityCompany", 9000, (people[0], 6000), (people[1], 4000)),         // does not add up
            await File("LimitedLiabilityCompany", 9000, (people[0], 9000)),                            // needs two owners
            await File("LimitedLiabilityCompany", 9000, (people[0], 5000), (people[0], 4000)),         // same person twice
            await File("LimitedLiabilityCompany", 9000, (people[0], 5000), (Guid.NewGuid(), 4000)),    // a stranger
            await File("LimitedLiabilityCompany", null, (people[0], 5000), (people[1], 4000)),         // parts of nothing
            await File("SoleTrader", 9000, (people[0], 9000)),                                         // no share capital
        ];
        Assert.All(refused, r => Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode));
    }

    [Fact]
    public async Task BecomingASoleTrader_RemovesTheShareCapital()
    {
        var (officer, id, name, _) = await ActiveCompanyAsync();
        var caseId = await CreatedAsync(await officer.PostAsJsonAsync(Amendments, new
        {
            businessRecordId = id, legalName = name, businessType = "SoleTrader", changeReason = "Company dissolved into sole trader",
        }));
        await ReviewAsync(officer, caseId);
        await ApproveAsync(caseId);

        Assert.Equal(JsonValueKind.Null, (await GetAsync(officer, $"/api/v1/business-records/{id}")).GetProperty("shareCapital").ValueKind);
        Assert.All((await GetAsync(officer, $"/api/v1/business-records/{id}/representatives")).EnumerateArray(),
            p => Assert.Equal(JsonValueKind.Null, p.GetProperty("capitalContribution").ValueKind));
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static Task<JsonElement> GetAsync(HttpClient client, string url) => client.GetFromJsonAsync<JsonElement>(url);

    private static async Task<string> CreatedAsync(HttpResponseMessage response)
    {
        Assert.True(response.StatusCode == HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
    }

    private static async Task ReviewAsync(HttpClient officer, string caseId, HttpClient? applicant = null)
    {
        await ServeDigitalFactory.AttachDocumentsForSubmissionAsync(applicant ?? officer, caseId);
        (await (applicant ?? officer).PostAsync($"/api/v1/registration-cases/{caseId}/submit", null)).EnsureSuccessStatusCode();
        (await officer.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/completeness-review", new { outcome = "Complete" })).EnsureSuccessStatusCode();
        (await officer.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/reviews", new { findings = "OK" })).EnsureSuccessStatusCode();
    }

    private async Task ApproveAsync(string caseId) =>
        (await (await _factory.CreateAdminClientAsync()).PostAsJsonAsync(
            $"/api/v1/registration-cases/{caseId}/decisions", new { outcome = "Approved", reasons = "OK" })).EnsureSuccessStatusCode();

    /// <summary>An active Lda with a capital of 10,000 held 6,000 / 4,000.</summary>
    private async Task<(HttpClient Officer, string Id, string Name, Guid[] People)> ActiveCompanyAsync()
    {
        var owner = await _factory.CreateUserClientAsync($"details-{Guid.NewGuid():N}@example.tl", "Applicant");
        var officer = await _factory.CreateOfficerClientAsync();
        var name = $"Details {Guid.NewGuid():N}";
        await _factory.ReserveNameAsync(owner, name);
        var caseId = await CreatedAsync(await owner.PostAsJsonAsync(
            "/api/v1/registration-cases", new { legalName = name, businessType = "LimitedLiabilityCompany" }));
        await ReviewAsync(officer, caseId, owner);
        await ApproveAsync(caseId);
        var id = (await GetAsync(officer, $"/api/v1/registration-cases/{caseId}")).GetProperty("businessRecordId").GetString()!;
        (await _factory.CommenceAsync(officer, id)).EnsureSuccessStatusCode();
        var people = (await GetAsync(officer, $"/api/v1/business-records/{id}/representatives")).EnumerateArray()
            .OrderByDescending(p => p.GetProperty("capitalContribution").GetDecimal())
            .Select(p => p.GetProperty("id").GetGuid()).ToArray();
        return (officer, id, name, people);
    }
}
