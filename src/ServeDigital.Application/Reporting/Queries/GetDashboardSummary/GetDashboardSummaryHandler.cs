using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;

namespace ServeDigital.Application.Reporting.Queries.GetDashboardSummary;

public sealed class GetDashboardSummaryHandler
{
    private readonly IApplicationDbContext _db;

    public GetDashboardSummaryHandler(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<DashboardSummaryDto> HandleAsync(
        GetDashboardSummaryQuery query,
        CancellationToken cancellationToken = default)
    {
        var totalCases = await _db.RegistrationCases.CountAsync(cancellationToken);

        var casesByStatusList = await _db.RegistrationCases
            .GroupBy(c => c.Status)
            .Select(g => new { Status = g.Key.ToString(), Count = g.Count() })
            .ToListAsync(cancellationToken);

        var casesByStatus = casesByStatusList.ToDictionary(k => k.Status, v => v.Count);

        var totalBusinessRecords = await _db.BusinessRecords.CountAsync(cancellationToken);

        var businessRecordsByStatusList = await _db.BusinessRecords
            .GroupBy(b => b.Status)
            .Select(g => new { Status = g.Key.ToString(), Count = g.Count() })
            .ToListAsync(cancellationToken);

        var businessRecordsByStatus = businessRecordsByStatusList.ToDictionary(k => k.Status, v => v.Count);

        var totalDocs = await _db.Documents.CountAsync(cancellationToken);

        var recentEvents = await _db.AuditEvents
            .AsNoTracking()
            .OrderByDescending(a => a.OccurredAtUtc)
            .Take(10)
            .Select(a => new DashboardAuditEventDto(
                a.Id,
                a.ActionType,
                a.TargetEntityType,
                a.TargetEntityId,
                a.Outcome,
                a.ActorUserId,
                a.OccurredAtUtc))
            .ToListAsync(cancellationToken);

        return new DashboardSummaryDto(
            totalCases,
            casesByStatus,
            totalBusinessRecords,
            businessRecordsByStatus,
            totalDocs,
            recentEvents,
            DateTime.UtcNow);
    }
}
