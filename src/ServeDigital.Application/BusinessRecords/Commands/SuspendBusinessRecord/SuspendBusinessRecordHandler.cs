using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;

namespace ServeDigital.Application.BusinessRecords.Commands.SuspendBusinessRecord;

public sealed class SuspendBusinessRecordHandler
{
    private readonly IApplicationDbContext _db;
    private readonly IAuditService _audit;

    public SuspendBusinessRecordHandler(IApplicationDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task HandleAsync(
        SuspendBusinessRecordCommand command,
        CancellationToken cancellationToken = default)
    {
        var record = await _db.BusinessRecords
            .Include(r => r.History)
            .FirstOrDefaultAsync(r => r.Id == command.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"Business record '{command.Id}' was not found.");

        record.Suspend(command.ActorUserId, command.Reason);

        await _audit.RecordAsync(
            actionType: "BusinessRecord.Suspended",
            targetEntityType: "BusinessRecord",
            targetEntityId: record.Id.ToString(),
            actorUserId: command.ActorUserId,
            detail: $"BusinessRecord '{record.Id}' suspended. Reason={command.Reason}",
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
    }
}
