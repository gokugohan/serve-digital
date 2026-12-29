using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;

namespace ServeDigital.Application.BusinessRecords.Commands.AddBusinessActivity;

public sealed class AddBusinessActivityHandler
{
    private readonly IApplicationDbContext _db;
    private readonly IAuditService _audit;

    public AddBusinessActivityHandler(IApplicationDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task<AddBusinessActivityResult> HandleAsync(
        AddBusinessActivityCommand command,
        CancellationToken cancellationToken = default)
    {
        var record = await _db.BusinessRecords
            .Include(r => r.Activities)
            .Include(r => r.History)
            .FirstOrDefaultAsync(r => r.Id == command.BusinessRecordId, cancellationToken)
            ?? throw new KeyNotFoundException($"Business record '{command.BusinessRecordId}' was not found.");

        await DirectEditRules.EnsureActivitiesAsync(_db, record, cancellationToken);

        var catalogActivity = await _db.EconomicActivities
            .FirstOrDefaultAsync(a => a.Id == command.EconomicActivityId, cancellationToken)
            ?? throw new KeyNotFoundException($"Activity '{command.EconomicActivityId}' was not found.");

        if (!catalogActivity.IsActive)
            throw new ArgumentException($"Activity '{catalogActivity.Code}' is retired and cannot be selected.", nameof(command.EconomicActivityId));

        var activity = record.AddActivity(
            catalogActivity.Id,
            catalogActivity.Code,
            catalogActivity.Name,
            command.IsPrimary,
            command.StartDate,
            command.ActorUserId);

        _db.BusinessActivities.Add(activity);

        await _audit.RecordAsync(
            actionType: "BusinessActivity.Added",
            targetEntityType: "BusinessRecord",
            targetEntityId: record.Id.ToString(),
            actorUserId: command.ActorUserId,
            detail: $"Activity '{activity.ActivityCode}' ({activity.Description}) added. IsPrimary={activity.IsPrimary}",
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        return new AddBusinessActivityResult(
            activity.Id,
            activity.BusinessRecordId,
            activity.EconomicActivityId,
            activity.ActivityCode,
            activity.Description,
            activity.IsPrimary,
            activity.StartDate,
            activity.EndDate,
            activity.IsActive);
    }
}
