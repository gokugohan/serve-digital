namespace ServeDigital.Application.BusinessRecords.Commands.RevokeBusinessRepresentative;

public sealed record RevokeBusinessRepresentativeCommand(
    Guid BusinessRecordId,
    Guid RepresentativeId,
    DateTime RevokedDate,
    string? Reason,
    Guid ActorUserId);
