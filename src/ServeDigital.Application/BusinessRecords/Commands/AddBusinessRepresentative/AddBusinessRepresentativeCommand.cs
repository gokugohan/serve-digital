namespace ServeDigital.Application.BusinessRecords.Commands.AddBusinessRepresentative;

public sealed record AddBusinessRepresentativeCommand(
    Guid BusinessRecordId,
    string FullName,
    string IdentificationNumber,
    string Role,
    DateTime AppointedDate,
    string? Notes,
    Guid ActorUserId);

public sealed record AddBusinessRepresentativeResult(
    Guid Id,
    Guid BusinessRecordId,
    string FullName,
    string IdentificationNumber,
    string Role,
    bool IsActive,
    DateTime AppointedDate,
    DateTime? RevokedDate,
    string? Notes);
