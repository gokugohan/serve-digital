namespace ServeDigital.Application.BusinessRecords.Queries.GetBusinessActivities;

public sealed record GetBusinessActivitiesQuery(Guid BusinessRecordId, bool? OnlyActive = null);

public sealed record BusinessActivityDto(
    Guid Id,
    Guid BusinessRecordId,
    string ActivityCode,
    string Description,
    bool IsPrimary,
    DateTime StartDate,
    DateTime? EndDate,
    bool IsActive);
