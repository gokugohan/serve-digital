using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;

namespace ServeDigital.Application.BusinessRecords.Commands.ActivateBusinessRecord;

public sealed class ActivateBusinessRecordHandler
{
    private readonly IApplicationDbContext _db;
    private readonly IAuditService _audit;

    public ActivateBusinessRecordHandler(IApplicationDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task HandleAsync(
        ActivateBusinessRecordCommand command,
        CancellationToken cancellationToken = default)
    {
        var record = await _db.BusinessRecords
            .Include(r => r.History)
            .FirstOrDefaultAsync(r => r.Id == command.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"Business record '{command.Id}' was not found.");

        record.Activate(command.ActorUserId);

        await _audit.RecordAsync(
            actionType: "BusinessRecord.Activated",
            targetEntityType: "BusinessRecord",
            targetEntityId: record.Id.ToString(),
            actorUserId: command.ActorUserId,
            detail: $"BusinessRecord '{record.Id}' activated.",
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
    }
}
