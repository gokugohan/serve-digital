using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;

namespace ServeDigital.Application.Notifications.Commands.MarkAllNotificationsRead;

public sealed class MarkAllNotificationsReadHandler
{
    private readonly IApplicationDbContext _db;

    public MarkAllNotificationsReadHandler(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task HandleAsync(
        MarkAllNotificationsReadCommand command,
        CancellationToken cancellationToken = default)
    {
        var unreadNotifications = await _db.Notifications
            .Where(n => n.RecipientUserId == command.RecipientUserId && !n.IsRead)
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;
        foreach (var n in unreadNotifications)
        {
            n.MarkAsRead(now);
        }

        await _db.SaveChangesAsync(cancellationToken);
    }
}
