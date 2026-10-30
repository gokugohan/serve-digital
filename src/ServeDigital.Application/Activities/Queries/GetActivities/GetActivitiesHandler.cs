using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Activities;
using ServeDigital.Application.Common.Interfaces;

namespace ServeDigital.Application.Activities.Queries.GetActivities;

public sealed class GetActivitiesHandler
{
    private readonly IApplicationDbContext _db;

    public GetActivitiesHandler(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<ActivityDto>> HandleAsync(
        GetActivitiesQuery query,
        CancellationToken cancellationToken = default)
    {
        var q = _db.EconomicActivities.AsQueryable();
        if (!query.IncludeInactive)
            q = q.Where(a => a.IsActive);

        var list = await q.OrderBy(a => a.Code).ToListAsync(cancellationToken);

        return list.Select(a => new ActivityDto(a.Id, a.Code, a.Name, a.IsActive, a.CreatedAtUtc, a.UpdatedAtUtc)).ToList();
    }
}
