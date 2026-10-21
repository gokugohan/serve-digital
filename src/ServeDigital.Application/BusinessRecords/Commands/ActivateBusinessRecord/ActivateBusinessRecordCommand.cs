namespace ServeDigital.Application.BusinessRecords.Commands.ActivateBusinessRecord;

public sealed record ActivateBusinessRecordCommand(
    Guid Id,
    Guid ActorUserId);
