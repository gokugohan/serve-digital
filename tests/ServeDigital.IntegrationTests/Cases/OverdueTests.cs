using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ServeDigital.Infrastructure.Jobs;
using ServeDigital.Infrastructure.Persistence;
using Xunit;

namespace ServeDigital.IntegrationTests.Cases;

/// <summary>Applications SERVE holds past the legal processing limit are flagged, listed and alerted once.</summary>
public class OverdueTests : IClassFixture<ServeDigitalFactory>
{
    private readonly ServeDigitalFactory _factory;

    public OverdueTests(ServeDigitalFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task SubmittedApplication_IsOnTrackUntilItsDeadline()
    {
        var caseId = await SubmitAsync();
        var officer = await _factory.CreateOfficerClientAsync();

        var detail = await officer.GetFromJsonAsync<JsonElement>($"/api/v1/registration-cases/{caseId}");

        Assert.Equal("OnTrack", detail.GetProperty("deadlineState").GetString());
    }

    [Fact]
    public async Task PastDeadline_IsListedAsOverdue_AndCountedOnTheDashboard()
    {
        var caseId = await SubmitAsync();
        await MoveDeadlineIntoThePastAsync(caseId);
        var supervisor = await _factory.CreateSupervisorClientAsync();

        var list = await supervisor.GetFromJsonAsync<JsonElement>("/api/v1/registration-cases?overdue=true&pageSize=100");
        var detail = await supervisor.GetFromJsonAsync<JsonElement>($"/api/v1/registration-cases/{caseId}");
        var dashboard = await supervisor.GetFromJsonAsync<JsonElement>("/api/v1/dashboard/summary");

        var item = Assert.Single(list.GetProperty("items").EnumerateArray(), i => i.GetProperty("id").GetString() == caseId);
        Assert.Equal("Overdue", item.GetProperty("deadlineState").GetString());
        Assert.Equal("Overdue", detail.GetProperty("deadlineState").GetString());
        Assert.True(dashboard.GetProperty("processing").GetProperty("overdue").GetInt32() >= 1);
    }

    [Fact]
    public async Task OverdueJob_AlertsTheAssignedOfficerOnce()
    {
        var caseId = await SubmitAsync();
        var officer = await _factory.CreateOfficerClientAsync();
        var officerId = (await officer.GetFromJsonAsync<JsonElement>("/api/v1/auth/me")).GetProperty("userId").GetString();
        (await (await _factory.CreateSupervisorClientAsync()).PostAsJsonAsync(
            $"/api/v1/registration-cases/{caseId}/assignments", new { officerUserId = officerId })).EnsureSuccessStatusCode();
        await MoveDeadlineIntoThePastAsync(caseId);

        await RunJobAsync();
        await RunJobAsync();

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var alerts = await db.Notifications
            .Where(n => n.RelatedEntityId == caseId && n.Title == "Application overdue")
            .ToListAsync();
        var alert = Assert.Single(alerts);
        Assert.Equal(Guid.Parse(officerId!), alert.RecipientUserId);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private async Task<string> SubmitAsync()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });
        (await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            displayName = "Overdue Applicant",
            email = $"overdue-{Guid.NewGuid():N}@example.tl",
            password = "Overdue1234",
        })).EnsureSuccessStatusCode();

        var name = $"Overdue {Guid.NewGuid():N}";
        await _factory.ReserveNameAsync(client, name);
        var create = await client.PostAsJsonAsync("/api/v1/registration-cases", new { legalName = name, businessType = "SoleTrader" });
        create.EnsureSuccessStatusCode();
        var caseId = (await create.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
        await ServeDigitalFactory.AttachDocumentsForSubmissionAsync(client, caseId);
        (await client.PostAsync($"/api/v1/registration-cases/{caseId}/submit", null)).EnsureSuccessStatusCode();
        return caseId;
    }

    private async Task MoveDeadlineIntoThePastAsync(string caseId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE cases.\"RegistrationCases\" SET \"CollectionDueAtUtc\" = {DateTime.UtcNow.AddDays(-1)} WHERE \"Id\" = {Guid.Parse(caseId)}");
    }

    private async Task RunJobAsync()
    {
        using var scope = _factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<OverdueApplicationsJob>().RunAsync();
    }
}
