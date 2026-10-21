namespace ServeDigital.Application.BusinessRecords.Commands.AddBusinessActivity;

public sealed record AddBusinessActivityCommand(
    Guid BusinessRecordId,
    string ActivityCode,
    string Description,
    bool IsPrimary,
    DateTime StartDate,
    Guid ActorUserId);

public sealed record AddBusinessActivityResult(
    Guid Id,
    Guid BusinessRecordId,
    string ActivityCode,
    string Description,
    bool IsPrimary,
    DateTime StartDate,
    DateTime? EndDate,
    bool IsActive);
