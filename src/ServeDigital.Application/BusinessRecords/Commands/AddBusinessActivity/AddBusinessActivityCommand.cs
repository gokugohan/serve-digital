namespace ServeDigital.Application.BusinessRecords.Commands.AddBusinessActivity;

public sealed record AddBusinessActivityCommand(
    Guid BusinessRecordId,
    Guid EconomicActivityId,
    bool IsPrimary,
    DateTime StartDate,
    Guid ActorUserId);

public sealed record AddBusinessActivityResult(
    Guid Id,
    Guid BusinessRecordId,
    Guid EconomicActivityId,
    string ActivityCode,
    string Description,
    bool IsPrimary,
    DateTime StartDate,
    DateTime? EndDate,
    bool IsActive);
