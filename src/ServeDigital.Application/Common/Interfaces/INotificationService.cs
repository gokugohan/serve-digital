using ServeDigital.Domain.Notifications;

namespace ServeDigital.Application.Common.Interfaces;

/// <summary>
/// Service for creating and dispatching in-application notifications.
/// Enforces Doc 05 FR-041.
/// </summary>
public interface INotificationService
{
    Task SendAsync(
        Guid recipientUserId,
        string title,
        string message,
        NotificationType type = NotificationType.Information,
        string? relatedEntityType = null,
        string? relatedEntityId = null,
        CancellationToken cancellationToken = default);
}
