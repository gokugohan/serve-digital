using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;

namespace ServeDigital.Application.BusinessRecords.Queries.GetBusinessActivities;

public sealed class GetBusinessActivitiesHandler
{
    private readonly IApplicationDbContext _db;

    public GetBusinessActivitiesHandler(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<BusinessActivityDto>> HandleAsync(
        GetBusinessActivitiesQuery query,
        CancellationToken cancellationToken = default)
    {
        var exists = await _db.BusinessRecords.AnyAsync(r => r.Id == query.BusinessRecordId, cancellationToken);
        if (!exists)
            throw new KeyNotFoundException($"Business record '{query.BusinessRecordId}' was not found.");

        var q = _db.BusinessActivities.Where(a => a.BusinessRecordId == query.BusinessRecordId);

        if (query.OnlyActive.HasValue && query.OnlyActive.Value)
        {
            var now = DateTime.UtcNow; // as BusinessActivity.IsActive
            q = q.Where(a => a.EndDate == null || a.EndDate > now);
        }

        var list = await q.OrderByDescending(a => a.IsPrimary)
            .ThenBy(a => a.ActivityCode)
            .ToListAsync(cancellationToken);

        return list.Select(a => new BusinessActivityDto(
            a.Id,
            a.BusinessRecordId,
            a.EconomicActivityId,
            a.ActivityCode,
            a.Description,
            a.IsPrimary,
            a.StartDate,
            a.EndDate,
            a.IsActive)).ToList();
    }
}
