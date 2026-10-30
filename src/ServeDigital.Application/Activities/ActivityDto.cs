using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.Activities;

public sealed record ActivityDto(
    Guid Id,
    string Code,
    string Name,
    string SectionCode,
    string SectionName,
    string DivisionCode,
    string GroupCode,
    bool IsActive,
    bool RequiresSectorLicence,
    string? LicensingAuthority,
    string RiskLevel,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public static class ActivityMapping
{
    public static ActivityDto ToDto(this EconomicActivity a) => new(
        a.Id,
        a.Code,
        a.Name,
        a.SectionCode,
        a.SectionName,
        a.DivisionCode,
        a.GroupCode,
        a.IsActive,
        a.RequiresSectorLicence,
        a.LicensingAuthority,
        a.RiskLevel.ToString(),
        a.CreatedAtUtc,
        a.UpdatedAtUtc);
}
