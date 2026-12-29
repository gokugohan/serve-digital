using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace ServeDigital.IntegrationTests.Cases;

/// <summary>
/// The rules administrators can switch: a name certificate for a change of name, and an issued certificate before
/// activation. The rules are shared by the whole system, so every test that checks or changes them lives in this
/// class, whose tests run one at a time, and puts back what it found.
/// </summary>
public class ConfigurableRulesTests : IClassFixture<ServeDigitalFactory>
{
    private const string Settings = "/api/v1/process-settings";
    private const string Amendments = "/api/v1/registration-cases/amendments";
    private readonly ServeDigitalFactory _factory;

    public ConfigurableRulesTests(ServeDigitalFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task OnlyAdministratorsCanChangeTheRules_AndBothMustBeGiven()
    {
        var admin = await _factory.CreateAdminClientAsync();
        var officer = await _factory.CreateOfficerClientAsync();
        var rules = new { requireNameCertificateForNameChange = false, requireCertificateBeforeActivation = false };

        Assert.Equal(HttpStatusCode.OK, (await officer.GetAsync(Settings)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await officer.PutAsJsonAsync(Settings, rules)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync(Settings)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await admin.PutAsJsonAsync(Settings, new { requireNameCertificateForNameChange = true })).StatusCode);
    }

    [Fact]
    public Task Activation_NeedsAnIssuedCertificate_WhenTheRuleIsOn() => WithRulesAsync(true, true, async () =>
    {
        var officer = await _factory.CreateOfficerClientAsync();
        var (_, businessId) = await ApprovedBusinessAsync();
        var url = $"/api/v1/business-records/{businessId}";

        var early = await officer.PostAsJsonAsync($"{url}/commencement", new { signedBy = "Ana" });
        Assert.Equal(HttpStatusCode.BadRequest, early.StatusCode);
        Assert.Contains("Issue the registration certificate first", await early.Content.ReadAsStringAsync());

        (await officer.PostAsync($"{url}/certificates/registration", null)).EnsureSuccessStatusCode();
        (await officer.PostAsJsonAsync($"{url}/commencement", new { signedBy = "Ana" })).EnsureSuccessStatusCode();
    });

    [Fact]
    public Task Activation_DoesNotNeedACertificate_WhenTheRuleIsOff() => WithRulesAsync(true, false, async () =>
    {
        var officer = await _factory.CreateOfficerClientAsync();
        var (_, businessId) = await ApprovedBusinessAsync();
        (await officer.PostAsJsonAsync($"/api/v1/business-records/{businessId}/commencement", new { signedBy = "Ana" }))
            .EnsureSuccessStatusCode();
    });

    [Fact]
    public Task NameChange_NeedsAndUsesUpACertificate_WhenTheRuleIsOn() => WithRulesAsync(true, true, async () =>
    {
        var (owner, businessId) = await ActiveBusinessAsync();
        var officer = await _factory.CreateOfficerClientAsync();
        var newName = $"Renamed {Guid.NewGuid():N}";

        var refused = await AmendAsync(owner, businessId, newName);
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Contains("name certificate", await refused.Content.ReadAsStringAsync());

        // Somebody else's certificate does not help the owner
        var stranger = await _factory.CreateUserClientAsync($"rules-{Guid.NewGuid():N}@example.tl", "Applicant");
        var strangersName = $"Stranger {Guid.NewGuid():N}";
        await _factory.ReserveNameAsync(stranger, strangersName);
        Assert.Equal(HttpStatusCode.BadRequest, (await AmendAsync(owner, businessId, strangersName)).StatusCode);

        await _factory.ReserveNameAsync(owner, newName);
        var caseId = await CreatedIdAsync(await AmendAsync(owner, businessId, newName));
        var detail = await owner.GetFromJsonAsync<JsonElement>($"/api/v1/registration-cases/{caseId}");
        Assert.True(detail.GetProperty("nameCertificateRequired").GetBoolean());
        await SubmitAndReviewAsync(owner, officer, caseId);
        (await DecideAsync(caseId, "Approved")).EnsureSuccessStatusCode();

        var record = await officer.GetFromJsonAsync<JsonElement>($"/api/v1/business-records/{businessId}");
        Assert.Equal(newName, record.GetProperty("legalName").GetString());
        var names = await owner.GetFromJsonAsync<JsonElement>("/api/v1/name-reservations?pageSize=100");
        var used = names.GetProperty("items").EnumerateArray().Single(n => n.GetProperty("name").GetString() == newName);
        Assert.NotEqual("Valid", used.GetProperty("state").GetString());
    });

    [Fact]
    public Task RejectedNameChange_FreesTheCertificate() => WithRulesAsync(true, true, async () =>
    {
        var (owner, businessId) = await ActiveBusinessAsync();
        var newName = $"Rejected {Guid.NewGuid():N}";
        await _factory.ReserveNameAsync(owner, newName);
        var caseId = await CreatedIdAsync(await AmendAsync(owner, businessId, newName));
        await SubmitAndReviewAsync(owner, await _factory.CreateOfficerClientAsync(), caseId);
        (await DecideAsync(caseId, "Rejected")).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Created, (await AmendAsync(owner, businessId, newName)).StatusCode);
    });

    [Fact]
    public Task ChangingOnlyTheLegalForm_NeedsNoCertificate() => WithRulesAsync(true, true, async () =>
    {
        var (owner, businessId) = await ActiveBusinessAsync();
        var current = (await (await _factory.CreateOfficerClientAsync())
            .GetFromJsonAsync<JsonElement>($"/api/v1/business-records/{businessId}")).GetProperty("legalName").GetString();
        Assert.Equal(HttpStatusCode.Created, (await AmendAsync(owner, businessId, $"{current}, Lda")).StatusCode);
    });

    [Fact]
    public Task NameChangeFiledWhileTheRuleWasOff_CannotBeApprovedOnceItIsOn() => WithRulesAsync(false, true, async () =>
    {
        var (owner, businessId) = await ActiveBusinessAsync();
        var caseId = await CreatedIdAsync(await AmendAsync(owner, businessId, $"Free {Guid.NewGuid():N}"));
        await SubmitAndReviewAsync(owner, await _factory.CreateOfficerClientAsync(), caseId);

        await SetRulesAsync(true, true);
        Assert.Equal(HttpStatusCode.BadRequest, (await DecideAsync(caseId, "Approved")).StatusCode);

        await SetRulesAsync(false, true);
        (await DecideAsync(caseId, "Approved")).EnsureSuccessStatusCode();
    });

    // ── Helpers ───────────────────────────────────────────────────────────────

    private async Task WithRulesAsync(bool nameCertificate, bool issuedCertificate, Func<Task> test)
    {
        var before = await (await _factory.CreateAdminClientAsync()).GetFromJsonAsync<JsonElement>(Settings);
        await SetRulesAsync(nameCertificate, issuedCertificate);
        try
        {
            await test();
        }
        finally
        {
            await SetRulesAsync(
                before.GetProperty("requireNameCertificateForNameChange").GetBoolean(),
                before.GetProperty("requireCertificateBeforeActivation").GetBoolean());
        }
    }

    private async Task SetRulesAsync(bool nameCertificate, bool issuedCertificate) =>
        (await (await _factory.CreateAdminClientAsync()).PutAsJsonAsync(Settings, new
        {
            requireNameCertificateForNameChange = nameCertificate,
            requireCertificateBeforeActivation = issuedCertificate,
        })).EnsureSuccessStatusCode();

    private static Task<HttpResponseMessage> AmendAsync(HttpClient client, string businessId, string name) =>
        client.PostAsJsonAsync(Amendments, new
        {
            businessRecordId = businessId, legalName = name, businessType = "SoleTrader", changeReason = "New brand",
        });

    private static async Task<string> CreatedIdAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
    }

    private static async Task SubmitAndReviewAsync(HttpClient applicant, HttpClient officer, string caseId)
    {
        await ServeDigitalFactory.AttachDocumentsForSubmissionAsync(applicant, caseId);
        (await applicant.PostAsync($"/api/v1/registration-cases/{caseId}/submit", null)).EnsureSuccessStatusCode();
        (await officer.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/completeness-review", new { outcome = "Complete" })).EnsureSuccessStatusCode();
        (await officer.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/reviews", new { findings = "OK" })).EnsureSuccessStatusCode();
    }

    private async Task<HttpResponseMessage> DecideAsync(string caseId, string outcome) =>
        await (await _factory.CreateAdminClientAsync()).PostAsJsonAsync(
            $"/api/v1/registration-cases/{caseId}/decisions", new { outcome, reasons = "Checked" });

    private async Task<(HttpClient Owner, string BusinessId)> ApprovedBusinessAsync()
    {
        var owner = await _factory.CreateUserClientAsync($"rules-{Guid.NewGuid():N}@example.tl", "Applicant");
        var officer = await _factory.CreateOfficerClientAsync();
        var name = $"Rules {Guid.NewGuid():N}";
        await _factory.ReserveNameAsync(owner, name);
        var caseId = await CreatedIdAsync(await owner.PostAsJsonAsync(
            "/api/v1/registration-cases", new { legalName = name, businessType = "SoleTrader" }));
        await SubmitAndReviewAsync(owner, officer, caseId);
        (await DecideAsync(caseId, "Approved")).EnsureSuccessStatusCode();
        var detail = await officer.GetFromJsonAsync<JsonElement>($"/api/v1/registration-cases/{caseId}");
        return (owner, detail.GetProperty("businessRecordId").GetString()!);
    }

    private async Task<(HttpClient Owner, string BusinessId)> ActiveBusinessAsync()
    {
        var (owner, businessId) = await ApprovedBusinessAsync();
        (await _factory.CommenceAsync(await _factory.CreateOfficerClientAsync(), businessId)).EnsureSuccessStatusCode();
        return (owner, businessId);
    }
}
