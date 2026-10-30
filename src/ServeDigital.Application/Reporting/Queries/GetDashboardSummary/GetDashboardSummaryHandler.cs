using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.CaseManagement;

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

        var now = DateTime.UtcNow;
        var withServe = RegistrationCase.WithServeStatuses;
        var held = _db.RegistrationCases.Where(c => withServe.Contains(c.Status) && c.CollectionDueAtUtc != null);
        var overdue = await held.CountAsync(c => c.CollectionDueAtUtc < now, cancellationToken);
        var dueSoon = await held.CountAsync(c => c.CollectionDueAtUtc >= now && c.CollectionDueAtUtc < now.AddDays(1), cancellationToken);

        var since = now.AddDays(-30);
        var decided = await _db.DecisionRecords
            .Where(d => d.DecidedAtUtc >= since)
            .Join(_db.RegistrationCases.Where(c => c.CollectionDueAtUtc != null),
                d => d.CaseId,
                c => c.Id,
                (d, c) => d.DecidedAtUtc <= c.CollectionDueAtUtc)
            .ToListAsync(cancellationToken);

        return new DashboardSummaryDto(
            totalCases,
            casesByStatus,
            totalBusinessRecords,
            businessRecordsByStatus,
            totalDocs,
            recentEvents,
            now,
            new ProcessingSummaryDto(overdue, dueSoon, decided.Count, decided.Count(onTime => onTime)));
    }
}
