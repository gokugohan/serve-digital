using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Activities;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.Activities.Commands.CreateActivity;

public sealed class CreateActivityHandler
{
    private readonly IApplicationDbContext _db;
    private readonly IAuditService _audit;

    public CreateActivityHandler(IApplicationDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task<ActivityDto> HandleAsync(CreateActivityCommand command, CancellationToken cancellationToken = default)
    {
        var normalizedCode = command.Code.Trim().ToUpperInvariant();
        var duplicate = await _db.EconomicActivities
            .AnyAsync(a => a.Code == normalizedCode, cancellationToken);
        if (duplicate)
            throw new ArgumentException($"Activity code '{normalizedCode}' already exists.", nameof(command.Code));

        var activity = new EconomicActivity(command.Code, command.Name);
        _db.EconomicActivities.Add(activity);

        await _audit.RecordAsync(
            actionType: "Activity.Created",
            targetEntityType: "EconomicActivity",
            targetEntityId: activity.Id.ToString(),
            actorUserId: command.ActorUserId,
            detail: $"Activity '{activity.Code}' ({activity.Name}) created.",
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        return new ActivityDto(activity.Id, activity.Code, activity.Name, activity.IsActive, activity.CreatedAtUtc, activity.UpdatedAtUtc);
    }
}
