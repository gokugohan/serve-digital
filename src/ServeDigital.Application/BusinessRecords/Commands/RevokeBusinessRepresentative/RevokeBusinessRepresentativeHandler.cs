using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;

namespace ServeDigital.Application.BusinessRecords.Commands.RevokeBusinessRepresentative;

public sealed class RevokeBusinessRepresentativeHandler
{
    private readonly IApplicationDbContext _db;
    private readonly IAuditService _audit;

    public RevokeBusinessRepresentativeHandler(IApplicationDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task HandleAsync(
        RevokeBusinessRepresentativeCommand command,
        CancellationToken cancellationToken = default)
    {
        var record = await _db.BusinessRecords
            .Include(r => r.Representatives)
            .Include(r => r.History)
            .FirstOrDefaultAsync(r => r.Id == command.BusinessRecordId, cancellationToken)
            ?? throw new KeyNotFoundException($"Business record '{command.BusinessRecordId}' was not found.");

        await DirectEditRules.EnsurePeopleAsync(_db, record, cancellationToken);
        record.RevokeRepresentative(command.RepresentativeId, command.RevokedDate, command.Reason, command.ActorUserId);

        await _audit.RecordAsync(
            actionType: "BusinessRepresentative.Revoked",
            targetEntityType: "BusinessRecord",
            targetEntityId: record.Id.ToString(),
            actorUserId: command.ActorUserId,
            detail: $"Representative '{command.RepresentativeId}' revoked on {command.RevokedDate:yyyy-MM-dd}. Reason: {command.Reason}",
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
    }
}
