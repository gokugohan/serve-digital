using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using ServeDigital.Infrastructure.Identity;
using Xunit;

namespace ServeDigital.IntegrationTests.Security;

/// <summary>
/// Session revocation (FR-005) and separation of duties (FR-004).
/// Uses freshly registered accounts so the shared test users' sessions are never revoked.
/// </summary>
public class SessionAndSegregationTests : IClassFixture<ServeDigitalFactory>
{
    private readonly ServeDigitalFactory _factory;

    public SessionAndSegregationTests(ServeDigitalFactory factory)
    {
        _factory = factory;
    }

    // ── Sessions ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task CopiedCookie_IsRejectedAfterSignOut()
    {
        var (client, cookie, _) = await RegisterAsync();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/auth/me")).StatusCode);

        (await client.PostAsync("/api/v1/auth/logout", null)).EnsureSuccessStatusCode();

        // Replay the cookie captured before sign-out from a separate client
        var replay = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/auth/me");
        request.Headers.Add("Cookie", cookie);
        var response = await replay.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task DeactivatedAccount_LosesAccessImmediately()
    {
        var (client, _, email) = await RegisterAsync();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/registration-cases")).StatusCode);

        using (var scope = _factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await users.FindByEmailAsync(email);
            user!.IsActive = false;
            await users.UpdateAsync(user);
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/registration-cases")).StatusCode);
    }

    // ── Separation of duties ──────────────────────────────────────────────────

    [Fact]
    public async Task Reviewer_CannotDecideTheSameApplication()
    {
        var officer = await _factory.CreateOfficerClientAsync();
        var caseId = await CaseAwaitingDecisionAsync(officer, reviewer: officer);

        var byReviewer = await officer.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/decisions",
            new { outcome = "Approved", reasons = "Own work" });
        var body = await byReviewer.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, byReviewer.StatusCode);
        Assert.Contains("Separation of duties", body);

        var admin = await _factory.CreateAdminClientAsync();
        var byOther = await admin.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/decisions",
            new { outcome = "Approved", reasons = "Independent decision" });
        Assert.Equal(HttpStatusCode.OK, byOther.StatusCode);
    }

    [Fact]
    public async Task CounterIntakeOfficer_CannotDecideTheApplicationTheyCaptured()
    {
        var admin = await _factory.CreateAdminClientAsync();
        var officer = await _factory.CreateOfficerClientAsync();
        var name = $"Segregation {Guid.NewGuid():N}";
        await _factory.ReserveNameAsync(admin, name);
        var capture = await admin.PostAsJsonAsync("/api/v1/registration-cases/intake", new
        {
            legalName = name,
            businessType = "SoleTrader",
            applicant = new
            {
                fullName = "Ana Pereira",
                identificationType = "NationalId",
                identificationNumber = "999",
                phoneNumber = "+670 7000 0000",
                capacity = "Owner",
            },
            address = new { municipality = "Dili", streetAddress = "Rua 1" },
            activities = new[] { new { economicActivityId = await _factory.ActivityIdAsync("4711"), isPrimary = true } },
            people = new[] { new { fullName = "Ana Pereira", identificationNumber = "999", role = "Owner" } },
        });
        capture.EnsureSuccessStatusCode();
        var caseId = (await capture.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
        await ServeDigitalFactory.AttachRequiredDocumentsAsync(admin, caseId, ServeDigital.Domain.Registry.BusinessType.SoleTrader);
        (await admin.PostAsync($"/api/v1/registration-cases/{caseId}/submit", null)).EnsureSuccessStatusCode();
        (await officer.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/completeness-review",
            new { outcome = "Complete" })).EnsureSuccessStatusCode();
        (await officer.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/reviews",
            new { findings = "OK" })).EnsureSuccessStatusCode();

        var byCapturer = await admin.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/decisions",
            new { outcome = "Approved", reasons = "Own intake" });

        Assert.Equal(HttpStatusCode.BadRequest, byCapturer.StatusCode);
        Assert.Contains("captured", await byCapturer.Content.ReadAsStringAsync());
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private async Task<(HttpClient Client, string Cookie, string Email)> RegisterAsync()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        var email = $"sec-{Guid.NewGuid():N}@example.tl";
        var response = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            displayName = "Security Test",
            email,
            password = "Security1234",
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var cookie = response.Headers.GetValues("Set-Cookie").First().Split(';')[0];
        return (client, cookie, email);
    }

    private async Task<string> CaseAwaitingDecisionAsync(HttpClient creator, HttpClient reviewer)
    {
        var name = $"Segregation {Guid.NewGuid():N}";
        await _factory.ReserveNameAsync(creator, name);
        var create = await creator.PostAsJsonAsync("/api/v1/registration-cases", new
        {
            legalName = name,
            businessType = "SoleTrader",
        });
        create.EnsureSuccessStatusCode();
        var caseId = (await create.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
        await ServeDigitalFactory.AttachDocumentsForSubmissionAsync(creator, caseId);
        (await creator.PostAsync($"/api/v1/registration-cases/{caseId}/submit", null)).EnsureSuccessStatusCode();
        (await reviewer.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/completeness-review",
            new { outcome = "Complete" })).EnsureSuccessStatusCode();
        (await reviewer.PostAsJsonAsync($"/api/v1/registration-cases/{caseId}/reviews",
            new { findings = "OK" })).EnsureSuccessStatusCode();
        return caseId;
    }
}
