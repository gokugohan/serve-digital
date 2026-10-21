namespace ServeDigital.Application.BusinessRecords.Commands.RevokeBusinessRecord;

public sealed record RevokeBusinessRecordCommand(
    Guid Id,
    Guid ActorUserId,
    string Reason);
