using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;

namespace ServeDigital.Application.Notifications.Queries.GetNotifications;

public sealed class GetNotificationsHandler
{
    private readonly IApplicationDbContext _db;

    public GetNotificationsHandler(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<GetNotificationsResult> HandleAsync(
        GetNotificationsQuery query,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var dbQuery = _db.Notifications
            .AsNoTracking()
            .Where(n => n.RecipientUserId == query.RecipientUserId);

        var unreadCount = await dbQuery
            .Where(n => !n.IsRead)
            .CountAsync(cancellationToken);

        if (query.OnlyUnread.HasValue && query.OnlyUnread.Value)
        {
            dbQuery = dbQuery.Where(n => !n.IsRead);
        }

        var totalCount = await dbQuery.CountAsync(cancellationToken);

        var items = await dbQuery
            .OrderByDescending(n => n.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(n => new NotificationItemDto(
                n.Id,
                n.Title,
                n.Message,
                n.Type.ToString(),
                n.IsRead,
                n.CreatedAtUtc,
                n.ReadAtUtc,
                n.RelatedEntityType,
                n.RelatedEntityId))
            .ToListAsync(cancellationToken);

        return new GetNotificationsResult(items, unreadCount, totalCount, page, pageSize);
    }
}
