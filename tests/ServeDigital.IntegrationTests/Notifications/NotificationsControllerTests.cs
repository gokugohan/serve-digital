using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Application.Notifications.Queries.GetNotifications;
using ServeDigital.Domain.Notifications;
using ServeDigital.Infrastructure.Identity;
using Xunit;

namespace ServeDigital.IntegrationTests.Notifications;

public class NotificationsControllerTests : IClassFixture<ServeDigitalFactory>
{
    private readonly ServeDigitalFactory _factory;

    public NotificationsControllerTests(ServeDigitalFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetNotifications_WhenUnauthenticated_Returns401()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/notifications");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetNotifications_AsOfficer_Returns200WithResult()
    {
        var client = await _factory.CreateOfficerClientAsync();

        var response = await client.GetAsync("/api/v1/notifications");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<GetNotificationsResult>();
        Assert.NotNull(result);
        Assert.True(result.TotalCount >= 0);
    }

    [Fact]
    public async Task MarkAsRead_WhenNotificationExists_UpdatesNotificationState()
    {
        await _factory.EnsureSeededAsync();
        var client = await _factory.CreateOfficerClientAsync();

        // Seed a test notification for the officer
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var officerUser = await userManager.FindByEmailAsync(ServeDigitalFactory.OfficerEmail);
        Assert.NotNull(officerUser);

        var notifService = scope.ServiceProvider.GetRequiredService<INotificationService>();
        await notifService.SendAsync(
            officerUser.Id,
            "Action Required",
            "Please review assigned case",
            NotificationType.ActionRequired);

        // Fetch notifications to get the newly created notification's ID
        var listResponse = await client.GetAsync("/api/v1/notifications?onlyUnread=true");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var listResult = await listResponse.Content.ReadFromJsonAsync<GetNotificationsResult>();
        Assert.NotNull(listResult);
        var createdNotif = listResult.Items.FirstOrDefault(n => n.Title == "Action Required");
        Assert.NotNull(createdNotif);
        Assert.False(createdNotif.IsRead);

        // Mark it as read
        var readResponse = await client.PostAsync($"/api/v1/notifications/{createdNotif.Id}/read", null);
        Assert.Equal(HttpStatusCode.OK, readResponse.StatusCode);

        // Verify it is no longer unread
        var verifyResponse = await client.GetAsync("/api/v1/notifications");
        var verifyResult = await verifyResponse.Content.ReadFromJsonAsync<GetNotificationsResult>();
        Assert.NotNull(verifyResult);
        var updated = verifyResult.Items.FirstOrDefault(n => n.Id == createdNotif.Id);
        Assert.NotNull(updated);
        Assert.True(updated.IsRead);
    }

    [Fact]
    public async Task MarkAllAsRead_MarksAllUnreadForUser()
    {
        await _factory.EnsureSeededAsync();
        var client = await _factory.CreateOfficerClientAsync();

        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var officerUser = await userManager.FindByEmailAsync(ServeDigitalFactory.OfficerEmail);
        Assert.NotNull(officerUser);

        var notifService = scope.ServiceProvider.GetRequiredService<INotificationService>();
        await notifService.SendAsync(
            officerUser.Id,
            "Notice 1",
            "Message 1",
            NotificationType.Information);
        await notifService.SendAsync(
            officerUser.Id,
            "Notice 2",
            "Message 2",
            NotificationType.Warning);

        var response = await client.PostAsync("/api/v1/notifications/read-all", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var listResponse = await client.GetAsync("/api/v1/notifications?onlyUnread=true");
        var listResult = await listResponse.Content.ReadFromJsonAsync<GetNotificationsResult>();
        Assert.NotNull(listResult);
        Assert.Equal(0, listResult.UnreadCount);
    }
}
