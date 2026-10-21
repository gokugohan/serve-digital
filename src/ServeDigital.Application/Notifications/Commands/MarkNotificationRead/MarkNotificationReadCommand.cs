namespace ServeDigital.Application.Notifications.Commands.MarkNotificationRead;

public sealed record MarkNotificationReadCommand(
    Guid NotificationId,
    Guid RecipientUserId);
