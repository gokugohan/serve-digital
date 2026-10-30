using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Activities;
using ServeDigital.Application.Common.Interfaces;

namespace ServeDigital.Application.Activities.Commands.UpdateActivity;

public sealed class UpdateActivityHandler
{
    private readonly IApplicationDbContext _db;
    private readonly IAuditService _audit;

    public UpdateActivityHandler(IApplicationDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task<ActivityDto> HandleAsync(UpdateActivityCommand command, CancellationToken cancellationToken = default)
    {
        var activity = await _db.EconomicActivities
            .FirstOrDefaultAsync(a => a.Id == command.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"Activity '{command.Id}' was not found.");

        var normalizedCode = command.Code.Trim().ToUpperInvariant();
        var duplicate = await _db.EconomicActivities
            .AnyAsync(a => a.Code == normalizedCode && a.Id != command.Id, cancellationToken);
        if (duplicate)
            throw new ArgumentException($"Activity code '{normalizedCode}' already exists.", nameof(command.Code));

        activity.Update(command.Code, command.Name);

        await _audit.RecordAsync(
            actionType: "Activity.Updated",
            targetEntityType: "EconomicActivity",
            targetEntityId: activity.Id.ToString(),
            actorUserId: command.ActorUserId,
            detail: $"Activity updated to '{activity.Code}' ({activity.Name}).",
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        return new ActivityDto(activity.Id, activity.Code, activity.Name, activity.IsActive, activity.CreatedAtUtc, activity.UpdatedAtUtc);
    }
}
