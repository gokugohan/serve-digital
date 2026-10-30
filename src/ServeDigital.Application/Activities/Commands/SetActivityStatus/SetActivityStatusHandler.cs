using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Activities;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.Activities.Commands.SetActivityStatus;

public sealed class SetActivityStatusHandler
{
    private readonly IApplicationDbContext _db;
    private readonly IAuditService _audit;

    public SetActivityStatusHandler(IApplicationDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task<ActivityDto> HandleAsync(RetireActivityCommand command, CancellationToken cancellationToken = default)
    {
        var activity = await GetAsync(command.Id, cancellationToken);
        activity.Retire();
        await RecordAndSaveAsync(activity, "Activity.Retired", "retired", command.ActorUserId, cancellationToken);
        return ToDto(activity);
    }

    public async Task<ActivityDto> HandleAsync(ReactivateActivityCommand command, CancellationToken cancellationToken = default)
    {
        var activity = await GetAsync(command.Id, cancellationToken);
        activity.Reactivate();
        await RecordAndSaveAsync(activity, "Activity.Reactivated", "reactivated", command.ActorUserId, cancellationToken);
        return ToDto(activity);
    }

    private async Task<EconomicActivity> GetAsync(Guid id, CancellationToken cancellationToken) =>
        await _db.EconomicActivities.FirstOrDefaultAsync(a => a.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Activity '{id}' was not found.");

    private async Task RecordAndSaveAsync(
        EconomicActivity activity, string actionType, string verb, Guid actorUserId, CancellationToken cancellationToken)
    {
        await _audit.RecordAsync(
            actionType: actionType,
            targetEntityType: "EconomicActivity",
            targetEntityId: activity.Id.ToString(),
            actorUserId: actorUserId,
            detail: $"Activity '{activity.Code}' ({activity.Name}) {verb}.",
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
    }

    private static ActivityDto ToDto(EconomicActivity a) =>
        new(a.Id, a.Code, a.Name, a.IsActive, a.CreatedAtUtc, a.UpdatedAtUtc);
}
