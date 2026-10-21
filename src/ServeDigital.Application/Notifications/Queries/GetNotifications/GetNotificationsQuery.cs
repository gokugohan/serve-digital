namespace ServeDigital.Application.Notifications.Queries.GetNotifications;

public sealed record GetNotificationsQuery(
    Guid RecipientUserId,
    bool? OnlyUnread = null,
    int Page = 1,
    int PageSize = 25);

public sealed record NotificationItemDto(
    Guid Id,
    string Title,
    string Message,
    string Type,
    bool IsRead,
    DateTime CreatedAtUtc,
    DateTime? ReadAtUtc,
    string? RelatedEntityType,
    string? RelatedEntityId);

public sealed record GetNotificationsResult(
    IReadOnlyList<NotificationItemDto> Items,
    int UnreadCount,
    int TotalCount,
    int Page,
    int PageSize);
