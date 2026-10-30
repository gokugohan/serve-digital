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
    DateTime GeneratedAtUtc,
    ProcessingSummaryDto Processing);

/// <summary>
/// Standing against the legal processing limit (DL 16/2017 art. 25): applications SERVE holds past or
/// near their deadline, and how many decisions of the last 30 days were made within it.
/// </summary>
public sealed record ProcessingSummaryDto(
    int Overdue,
    int DueWithinOneDay,
    int DecidedLast30Days,
    int DecidedOnTimeLast30Days);
