using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;

namespace ServeDigital.Application.Notifications.Commands.MarkNotificationRead;

public sealed class MarkNotificationReadHandler
{
    private readonly IApplicationDbContext _db;

    public MarkNotificationReadHandler(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task HandleAsync(
        MarkNotificationReadCommand command,
        CancellationToken cancellationToken = default)
    {
        var notification = await _db.Notifications
            .FirstOrDefaultAsync(n => n.Id == command.NotificationId && n.RecipientUserId == command.RecipientUserId, cancellationToken)
            ?? throw new KeyNotFoundException($"Notification '{command.NotificationId}' was not found.");

        notification.MarkAsRead();

        await _db.SaveChangesAsync(cancellationToken);
    }
}
