using Microsoft.Extensions.Logging;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.Notifications;

namespace ServeDigital.Infrastructure.Notifications;

/// <summary>
/// Persists in-application notifications to the database.
/// Enforces Doc 05 FR-041.
/// </summary>
public sealed class NotificationService : INotificationService
{
    private readonly IApplicationDbContext _db;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(
        IApplicationDbContext db,
        ILogger<NotificationService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task SendAsync(
        Guid recipientUserId,
        string title,
        string message,
        NotificationType type = NotificationType.Information,
        string? relatedEntityType = null,
        string? relatedEntityId = null,
        CancellationToken cancellationToken = default)
    {
        var notification = new Notification(
            recipientUserId,
            title,
            message,
            type,
            relatedEntityType,
            relatedEntityId);

        await _db.Notifications.AddAsync(notification, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Notification created for user {UserId}: {Title}", recipientUserId, title);
    }
}
