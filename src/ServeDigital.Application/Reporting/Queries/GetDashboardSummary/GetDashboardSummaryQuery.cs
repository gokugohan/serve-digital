namespace ServeDigital.Application.Reporting.Queries.GetDashboardSummary;

public sealed record GetDashboardSummaryQuery;

public sealed record DashboardAuditEventDto(
    Guid Id,
    string ActionType,
    string TargetEntityType,
    string TargetEntityId,
    string Outcome,
    Guid? ActorUserId,
    DateTime OccurredAtUtc);

public sealed record DashboardSummaryDto(
    int TotalCases,
    IReadOnlyDictionary<string, int> CasesByStatus,
    int TotalBusinessRecords,
    IReadOnlyDictionary<string, int> BusinessRecordsByStatus,
    int TotalDocuments,
    IReadOnlyList<DashboardAuditEventDto> RecentActivity,
    DateTime GeneratedAtUtc);
