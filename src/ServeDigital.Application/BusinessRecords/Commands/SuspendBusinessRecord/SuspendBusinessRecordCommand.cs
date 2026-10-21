namespace ServeDigital.Application.BusinessRecords.Commands.SuspendBusinessRecord;

public sealed record SuspendBusinessRecordCommand(
    Guid Id,
    Guid ActorUserId,
    string Reason);
