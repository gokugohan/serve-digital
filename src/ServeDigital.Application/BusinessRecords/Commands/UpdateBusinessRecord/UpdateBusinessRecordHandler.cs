using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;

namespace ServeDigital.Application.BusinessRecords.Commands.UpdateBusinessRecord;

public sealed class UpdateBusinessRecordHandler
{
    private readonly IApplicationDbContext _db;
    private readonly IAuditService _audit;

    public UpdateBusinessRecordHandler(IApplicationDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task HandleAsync(
        UpdateBusinessRecordCommand command,
        CancellationToken cancellationToken = default)
    {
        var record = await _db.BusinessRecords
            .Include(r => r.History)
            .FirstOrDefaultAsync(r => r.Id == command.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"Business record '{command.Id}' was not found.");

        await DirectEditRules.EnsureIdentityAsync(_db, record, cancellationToken);
        record.Update(command.LegalName, command.BusinessType, command.ActorUserId, command.Reason);

        await _audit.RecordAsync(
            actionType: "BusinessRecord.Updated",
            targetEntityType: "BusinessRecord",
            targetEntityId: record.Id.ToString(),
            actorUserId: command.ActorUserId,
            detail: $"Updated LegalName={record.LegalName}; BusinessType={record.BusinessType}; Reason={command.Reason}",
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
    }
}
