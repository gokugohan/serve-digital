using ServeDigital.Domain.Common;

namespace ServeDigital.Domain.Notifications;

/// <summary>
/// In-application notification or operational alert directed to a specific user.
/// Enforces Doc 05 FR-041.
/// </summary>
public sealed class Notification : Entity
{
    public Guid RecipientUserId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Message { get; private set; } = string.Empty;
    public NotificationType Type { get; private set; }
    public bool IsRead { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? ReadAtUtc { get; private set; }
    public string? RelatedEntityType { get; private set; }
    public string? RelatedEntityId { get; private set; }

    private Notification() { } // EF Core

    public Notification(
        Guid recipientUserId,
        string title,
        string message,
        NotificationType type = NotificationType.Information,
        string? relatedEntityType = null,
        string? relatedEntityId = null,
        DateTime? createdAtUtc = null)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Title must not be empty.", nameof(title));

        if (title.Length > 200)
            throw new ArgumentException("Title must not exceed 200 characters.", nameof(title));

        if (string.IsNullOrWhiteSpace(message))
            throw new ArgumentException("Message must not be empty.", nameof(message));

        Id = Guid.NewGuid();
        RecipientUserId = recipientUserId;
        Title = title.Trim();
        Message = message.Trim();
        Type = type;
        IsRead = false;
        CreatedAtUtc = createdAtUtc ?? DateTime.UtcNow;
        RelatedEntityType = relatedEntityType?.Trim();
        RelatedEntityId = relatedEntityId?.Trim();
    }

    public void MarkAsRead(DateTime? readAtUtc = null)
    {
        if (!IsRead)
        {
            IsRead = true;
            ReadAtUtc = readAtUtc ?? DateTime.UtcNow;
        }
    }
}
