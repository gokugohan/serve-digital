using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace ServeDigital.IntegrationTests.BusinessRecords;

public class ActivitiesAndRepresentativesControllerTests : IClassFixture<ServeDigitalFactory>
{
    private readonly ServeDigitalFactory _factory;

    public ActivitiesAndRepresentativesControllerTests(ServeDigitalFactory factory)
    {
        _factory = factory;
    }

    private async Task<string> CreateActiveBusinessRecordAsync(HttpClient officerClient, string legalName)
    {
        var createResp = await officerClient.PostAsJsonAsync("/api/v1/business-records", new
        {
            legalName,
            businessType = "LimitedLiabilityCompany"
        });
        createResp.EnsureSuccessStatusCode();
        var recordId = (await createResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;

        var activateResp = await officerClient.PostAsync($"/api/v1/business-records/{recordId}/activate", null);
        activateResp.EnsureSuccessStatusCode();

        return recordId;
    }

    [Fact]
    public async Task AddActivity_WhenUnauthenticated_Returns401()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync($"/api/v1/business-records/{Guid.NewGuid()}/activities", new
        {
            activityCode = "6201",
            description = "Computer programming activities",
            isPrimary = true
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AddActivity_AsApplicant_Returns403Forbidden()
    {
        var applicantClient = await _factory.CreateApplicantClientAsync();

        var response = await applicantClient.PostAsJsonAsync($"/api/v1/business-records/{Guid.NewGuid()}/activities", new
        {
            activityCode = "6201",
            description = "Computer programming activities",
            isPrimary = true
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Activities_Add_List_And_End_Lifecycle_WorksCorrectly()
    {
        var officerClient = await _factory.CreateOfficerClientAsync();
        var recordId = await CreateActiveBusinessRecordAsync(officerClient, $"Activity Test {Guid.NewGuid():N}");

        // 1. Initial activities list is empty
        var initialListResp = await officerClient.GetAsync($"/api/v1/business-records/{recordId}/activities");
        Assert.Equal(HttpStatusCode.OK, initialListResp.StatusCode);
        var initialList = await initialListResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, initialList.GetArrayLength());

        // 2. Add primary economic activity
        var addResp1 = await officerClient.PostAsJsonAsync($"/api/v1/business-records/{recordId}/activities", new
        {
            activityCode = "6201",
            description = "Software development and computer programming",
            isPrimary = true,
            startDate = "2026-01-01T00:00:00Z"
        });
        Assert.Equal(HttpStatusCode.Created, addResp1.StatusCode);
        var act1 = await addResp1.Content.ReadFromJsonAsync<JsonElement>();
        var act1Id = act1.GetProperty("id").GetString()!;
        Assert.True(act1.GetProperty("isPrimary").GetBoolean());
        Assert.True(act1.GetProperty("isActive").GetBoolean());

        // 3. Add secondary economic activity with isPrimary = true (should demote act1)
        var addResp2 = await officerClient.PostAsJsonAsync($"/api/v1/business-records/{recordId}/activities", new
        {
            activityCode = "6202",
            description = "Computer consultancy activities",
            isPrimary = true,
            startDate = "2026-02-01T00:00:00Z"
        });
        Assert.Equal(HttpStatusCode.Created, addResp2.StatusCode);
        var act2 = await addResp2.Content.ReadFromJsonAsync<JsonElement>();
        var act2Id = act2.GetProperty("id").GetString()!;
        Assert.True(act2.GetProperty("isPrimary").GetBoolean());

        // 4. List activities and verify act1 is now secondary and act2 is primary
        var listResp = await officerClient.GetAsync($"/api/v1/business-records/{recordId}/activities");
        var list = await listResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, list.GetArrayLength());

        var items = list.EnumerateArray().ToList();
        var item1 = items.First(i => i.GetProperty("id").GetString() == act1Id);
        var item2 = items.First(i => i.GetProperty("id").GetString() == act2Id);
        Assert.False(item1.GetProperty("isPrimary").GetBoolean(), "act1 should have been demoted to non-primary");
        Assert.True(item2.GetProperty("isPrimary").GetBoolean(), "act2 should be primary");

        // 5. End activity 1
        var endResp = await officerClient.DeleteAsync($"/api/v1/business-records/{recordId}/activities/{act1Id}?endDate=2026-12-31T00:00:00Z");
        Assert.Equal(HttpStatusCode.OK, endResp.StatusCode);

        // 6. Verify list has act1 marked with endDate
        var listRespAfter = await officerClient.GetAsync($"/api/v1/business-records/{recordId}/activities");
        var listAfter = await listRespAfter.Content.ReadFromJsonAsync<JsonElement>();
        var item1After = listAfter.EnumerateArray().First(i => i.GetProperty("id").GetString() == act1Id);
        Assert.NotEqual(JsonValueKind.Null, item1After.GetProperty("endDate").ValueKind);
    }

    [Fact]
    public async Task Representatives_Add_List_And_Revoke_Lifecycle_WorksCorrectly()
    {
        var officerClient = await _factory.CreateOfficerClientAsync();
        var recordId = await CreateActiveBusinessRecordAsync(officerClient, $"Rep Test {Guid.NewGuid():N}");

        // 1. Initial representatives list is empty
        var initialListResp = await officerClient.GetAsync($"/api/v1/business-records/{recordId}/representatives");
        Assert.Equal(HttpStatusCode.OK, initialListResp.StatusCode);
        var initialList = await initialListResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, initialList.GetArrayLength());

        // 2. Add authorized representative (Managing Director)
        var addResp = await officerClient.PostAsJsonAsync($"/api/v1/business-records/{recordId}/representatives", new
        {
            fullName = "Maria Da Costa Santos",
            identificationNumber = "BI-99887766",
            role = "Managing Director",
            appointedDate = "2026-01-15T00:00:00Z",
            notes = "Appointed by Board Resolution #12/2026"
        });
        Assert.Equal(HttpStatusCode.Created, addResp.StatusCode);
        var rep = await addResp.Content.ReadFromJsonAsync<JsonElement>();
        var repId = rep.GetProperty("id").GetString()!;
        Assert.True(rep.GetProperty("isActive").GetBoolean());
        Assert.Equal("Managing Director", rep.GetProperty("role").GetString());

        // 3. List representatives
        var listResp = await officerClient.GetAsync($"/api/v1/business-records/{recordId}/representatives");
        var list = await listResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, list.GetArrayLength());
        Assert.Equal("Maria Da Costa Santos", list[0].GetProperty("fullName").GetString());

        // 4. Revoke representative
        var revokeResp = await officerClient.PostAsJsonAsync($"/api/v1/business-records/{recordId}/representatives/{repId}/revoke", new
        {
            revokedDate = "2026-10-20T00:00:00Z",
            reason = "Resigned from board"
        });
        Assert.Equal(HttpStatusCode.OK, revokeResp.StatusCode);

        // 5. Verify representative is no longer active
        var listRespAfter = await officerClient.GetAsync($"/api/v1/business-records/{recordId}/representatives");
        var listAfter = await listRespAfter.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(listAfter[0].GetProperty("isActive").GetBoolean());
        Assert.NotEqual(JsonValueKind.Null, listAfter[0].GetProperty("revokedDate").ValueKind);
        Assert.Contains("Resigned from board", listAfter[0].GetProperty("notes").GetString()!);

        // 6. Verify onlyActive filter excludes revoked representative
        var activeListResp = await officerClient.GetAsync($"/api/v1/business-records/{recordId}/representatives?onlyActive=true");
        var activeList = await activeListResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, activeList.GetArrayLength());
    }
}
