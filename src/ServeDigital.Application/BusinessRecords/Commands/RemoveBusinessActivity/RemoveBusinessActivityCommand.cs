namespace ServeDigital.Application.BusinessRecords.Commands.RemoveBusinessActivity;

public sealed record RemoveBusinessActivityCommand(
    Guid BusinessRecordId,
    Guid ActivityId,
    DateTime EndDate,
    Guid ActorUserId);
