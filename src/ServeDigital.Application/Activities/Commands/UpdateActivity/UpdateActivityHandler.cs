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

        activity.UpdateLicensing(command.RequiresSectorLicence, command.LicensingAuthority, command.RiskLevel);

        await _audit.RecordAsync(
            actionType: "Activity.Updated",
            targetEntityType: "EconomicActivity",
            targetEntityId: activity.Id.ToString(),
            actorUserId: command.ActorUserId,
            detail: activity.RequiresSectorLicence
                ? $"Activity '{activity.Code}' needs a sector licence ({activity.LicensingAuthority ?? "authority not set"}), risk {activity.RiskLevel}."
                : $"Activity '{activity.Code}' needs no sector licence, risk {activity.RiskLevel}.",
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        return activity.ToDto();
    }
}
