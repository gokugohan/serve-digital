using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ServeDigital.IntegrationTests.BusinessRecords;

/// <summary>Public verification by business number, the TIN, and sector-licence flags on activities.</summary>
public class RegisterDetailsTests : IClassFixture<ServeDigitalFactory>
{
    private readonly ServeDigitalFactory _factory;

    public RegisterDetailsTests(ServeDigitalFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task PublicVerification_ShowsActiveBusinesses_ButNotOnesStillBeingSetUp()
    {
        var officer = await _factory.CreateOfficerClientAsync();
        var (id, number) = await CreateRecordAsync(officer);
        var anonymous = _factory.CreateClient();

        var beforeCollection = await anonymous.GetAsync($"/api/v1/public/businesses/{number}");
        (await _factory.CommenceAsync(officer, id)).EnsureSuccessStatusCode();
        var verified = await anonymous.GetFromJsonAsync<JsonElement>($"/api/v1/public/businesses/{number}");
        var unknown = await anonymous.GetAsync("/api/v1/public/businesses/TL-99999999");

        Assert.Equal(HttpStatusCode.NotFound, beforeCollection.StatusCode);
        Assert.Equal("Active", verified.GetProperty("status").GetString());
        Assert.Equal(number, verified.GetProperty("businessNumber").GetString());
        Assert.Equal("5611", verified.GetProperty("activities")[0].GetProperty("code").GetString());
        Assert.False(verified.TryGetProperty("taxIdentificationNumber", out _));
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
    }

    [Fact]
    public async Task Tin_IsRecordedOnce_AndCannotBeReusedByAnotherBusiness()
    {
        var officer = await _factory.CreateOfficerClientAsync();
        var (first, _) = await CreateRecordAsync(officer);
        var (second, _) = await CreateRecordAsync(officer);
        var tin = $"T{Random.Shared.NextInt64(1_000_000_000, 9_999_999_999)}";

        var set = await officer.PutAsJsonAsync($"/api/v1/business-records/{first}/tin", new { tin });
        var reused = await officer.PutAsJsonAsync($"/api/v1/business-records/{second}/tin", new { tin });
        var byApplicant = await (await _factory.CreateApplicantClientAsync())
            .PutAsJsonAsync($"/api/v1/business-records/{first}/tin", new { tin = "T123" });
        var record = await officer.GetFromJsonAsync<JsonElement>($"/api/v1/business-records/{first}");

        Assert.Equal(HttpStatusCode.OK, set.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, reused.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, byApplicant.StatusCode);
        Assert.Equal(tin, record.GetProperty("taxIdentificationNumber").GetString());
    }

    [Fact]
    public async Task Administrator_CanFlagActivitiesThatNeedASectorLicence()
    {
        var admin = await _factory.CreateAdminClientAsync();
        // 4772: retail sale of pharmaceutical products, which needs a Ministry of Health licence
        var pharmacy = await _factory.ActivityIdAsync("4772");

        var updated = await admin.PutAsJsonAsync($"/api/v1/activities/{pharmacy}", new
        {
            requiresSectorLicence = true,
            licensingAuthority = "Ministry of Health",
            riskLevel = "High",
        });
        var body = await updated.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.Equal("4772", body.GetProperty("code").GetString());
        Assert.Equal("G", body.GetProperty("sectionCode").GetString());
        Assert.True(body.GetProperty("requiresSectorLicence").GetBoolean());
        Assert.Equal("Ministry of Health", body.GetProperty("licensingAuthority").GetString());
        Assert.Equal("High", body.GetProperty("riskLevel").GetString());
    }

    [Fact]
    public async Task Catalog_IsTheOfficialClassification_AndCannotBeExtended()
    {
        var admin = await _factory.CreateAdminClientAsync();

        var catalog = await admin.GetFromJsonAsync<JsonElement>("/api/v1/activities?includeInactive=true");
        var create = await admin.PostAsJsonAsync("/api/v1/activities", new { code = "X1", name = "Made up" });

        Assert.Equal(397, catalog.GetArrayLength());
        Assert.All(catalog.EnumerateArray(), a => Assert.Matches("^[0-9]{4}$", a.GetProperty("code").GetString()));
        Assert.All(catalog.EnumerateArray(), a => Assert.Matches("^[A-U]$", a.GetProperty("sectionCode").GetString()));
        Assert.Equal(HttpStatusCode.MethodNotAllowed, create.StatusCode);
    }

    [Fact]
    public async Task Classification_IsArrangedAsTheDecreeListsIt()
    {
        var officer = await _factory.CreateOfficerClientAsync();

        var tree = await officer.GetFromJsonAsync<JsonElement>("/api/v1/activities/classification?includeInactive=true");
        var sections = tree.EnumerateArray().ToList();
        var classes = sections
            .SelectMany(s => s.GetProperty("divisions").EnumerateArray())
            .SelectMany(d => d.GetProperty("groups").EnumerateArray())
            .SelectMany(g => g.GetProperty("classes").EnumerateArray())
            .ToList();
        var restaurants = sections.Single(s => s.GetProperty("code").GetString() == "I")
            .GetProperty("divisions").EnumerateArray().Single(d => d.GetProperty("code").GetString() == "56")
            .GetProperty("groups").EnumerateArray().Single(g => g.GetProperty("code").GetString() == "561");

        Assert.Equal(21, sections.Count);
        Assert.Equal("A", sections[0].GetProperty("code").GetString());
        Assert.Equal(397, classes.Count);
        Assert.Equal("5611", restaurants.GetProperty("classes")[0].GetProperty("code").GetString());
        Assert.Equal("56", restaurants.GetProperty("classes")[0].GetProperty("divisionCode").GetString());
    }

    /// <summary>A draft business with a NUE-style number and one activity; returns its ID and number.</summary>
    private async Task<(string Id, string Number)> CreateRecordAsync(HttpClient officer)
    {
        var create = await officer.PostAsJsonAsync("/api/v1/business-records", new
        {
            legalName = $"Verify {Guid.NewGuid():N}",
            businessType = "SoleTrader",
        });
        create.EnsureSuccessStatusCode();
        var id = (await create.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
        var restaurant = await _factory.ActivityIdAsync("5611");
        (await officer.PostAsJsonAsync($"/api/v1/business-records/{id}/activities",
            new { economicActivityId = restaurant, isPrimary = true })).EnsureSuccessStatusCode();

        // Records created directly by staff get their number here; approval assigns it otherwise
        var number = $"TL-T{Random.Shared.Next(1_000_000, 9_999_999)}";
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ServeDigital.Infrastructure.Persistence.ApplicationDbContext>();
        var record = await db.BusinessRecords.FindAsync(Guid.Parse(id));
        record!.AssignBusinessNumber(number, Guid.NewGuid());
        await db.SaveChangesAsync();
        return (id, number);
    }
}
