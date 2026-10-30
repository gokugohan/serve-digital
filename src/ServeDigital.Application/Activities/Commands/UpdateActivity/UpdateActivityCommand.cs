using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.Activities.Commands.UpdateActivity;

/// <summary>Updates an activity's licensing guidance; code and name come from the decree.</summary>
public sealed record UpdateActivityCommand(
    Guid Id,
    Guid ActorUserId,
    bool RequiresSectorLicence,
    string? LicensingAuthority,
    ActivityRiskLevel RiskLevel);
