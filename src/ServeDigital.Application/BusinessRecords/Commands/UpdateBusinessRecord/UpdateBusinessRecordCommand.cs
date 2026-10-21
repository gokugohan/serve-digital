using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.BusinessRecords.Commands.UpdateBusinessRecord;

public sealed record UpdateBusinessRecordCommand(
    Guid Id,
    string LegalName,
    BusinessType BusinessType,
    Guid ActorUserId,
    string? Reason = null);
