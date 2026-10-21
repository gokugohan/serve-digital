using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;

namespace ServeDigital.Application.BusinessRecords.Commands.RevokeBusinessRecord;

public sealed class RevokeBusinessRecordHandler
{
    private readonly IApplicationDbContext _db;
    private readonly IAuditService _audit;

    public RevokeBusinessRecordHandler(IApplicationDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task HandleAsync(
        RevokeBusinessRecordCommand command,
        CancellationToken cancellationToken = default)
    {
        var record = await _db.BusinessRecords
            .Include(r => r.History)
            .FirstOrDefaultAsync(r => r.Id == command.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"Business record '{command.Id}' was not found.");

        record.Revoke(command.ActorUserId, command.Reason);

        await _audit.RecordAsync(
            actionType: "BusinessRecord.Revoked",
            targetEntityType: "BusinessRecord",
            targetEntityId: record.Id.ToString(),
            actorUserId: command.ActorUserId,
            detail: $"BusinessRecord '{record.Id}' revoked. Reason={command.Reason}",
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
    }
}
