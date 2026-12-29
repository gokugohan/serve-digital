using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;

namespace ServeDigital.Application.BusinessRecords.Commands.RemoveBusinessActivity;

public sealed class RemoveBusinessActivityHandler
{
    private readonly IApplicationDbContext _db;
    private readonly IAuditService _audit;

    public RemoveBusinessActivityHandler(IApplicationDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task HandleAsync(
        RemoveBusinessActivityCommand command,
        CancellationToken cancellationToken = default)
    {
        var record = await _db.BusinessRecords
            .Include(r => r.Activities)
            .Include(r => r.History)
            .FirstOrDefaultAsync(r => r.Id == command.BusinessRecordId, cancellationToken)
            ?? throw new KeyNotFoundException($"Business record '{command.BusinessRecordId}' was not found.");

        await DirectEditRules.EnsureActivitiesAsync(_db, record, cancellationToken);
        record.RemoveActivity(command.ActivityId, command.EndDate, command.ActorUserId);

        await _audit.RecordAsync(
            actionType: "BusinessActivity.Ended",
            targetEntityType: "BusinessRecord",
            targetEntityId: record.Id.ToString(),
            actorUserId: command.ActorUserId,
            detail: $"Activity '{command.ActivityId}' ended on {command.EndDate:yyyy-MM-dd}",
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
    }
}
