using ServeDigital.Domain.Common;

namespace ServeDigital.Domain.Registry;

/// <summary>Risk class used by the Ministry of Commerce and Industry for licensing (provisional).</summary>
public enum ActivityRiskLevel
{
    Unclassified = 0,
    Low = 1,
    Medium = 2,
    High = 3,
}

/// <summary>
/// A class of the Classificação das Atividades Económicas de Timor-Leste (annex to Decree-Law
/// 83/2022). The catalog holds exactly the classes the decree publishes: code, name and section come
/// from the decree and are seeded by migration, so they are not editable here. Officers and applicants
/// select from it; Administrators only add licensing guidance or retire a class.
/// </summary>
public sealed class EconomicActivity : Entity
{
    /// <summary>The four-digit class code, e.g. "5611".</summary>
    public string Code { get; private set; } = string.Empty;
    /// <summary>The class name as published (Portuguese).</summary>
    public string Name { get; private set; } = string.Empty;
    /// <summary>The section letter, A to U.</summary>
    public string SectionCode { get; private set; } = string.Empty;
    public string SectionName { get; private set; } = string.Empty;
    /// <summary>The three-digit group the class belongs to, e.g. "561"; its first two digits are the division.</summary>
    public string GroupCode { get; private set; } = string.Empty;
    public string DivisionCode => GroupCode.Length >= 2 ? GroupCode[..2] : string.Empty;
    public bool IsActive { get; private set; }
    /// <summary>
    /// The activity also needs a licence from a sector authority before the business may carry it out.
    /// Licensing is outside SERVE (Ministry of Commerce and Industry, lic.mci.gov.tl); this only informs.
    /// </summary>
    public bool RequiresSectorLicence { get; private set; }
    /// <summary>Who issues the sector licence, e.g. "Ministry of Health".</summary>
    public string? LicensingAuthority { get; private set; }
    public ActivityRiskLevel RiskLevel { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    private EconomicActivity() { } // EF Core

    public EconomicActivity(
        string code,
        string name,
        string sectionCode,
        string sectionName,
        string groupCode,
        bool requiresSectorLicence = false,
        string? licensingAuthority = null,
        ActivityRiskLevel riskLevel = ActivityRiskLevel.Unclassified)
    {
        SetCode(code);
        SetName(name);
        SectionCode = Guard.Required(sectionCode, nameof(sectionCode), 1).ToUpperInvariant();
        SectionName = Guard.Required(sectionName, nameof(sectionName), 200);
        GroupCode = Guard.Required(groupCode, nameof(groupCode), 3);
        if (!Code.StartsWith(GroupCode, StringComparison.Ordinal))
            throw new ArgumentException($"Class '{Code}' does not belong to group '{GroupCode}'.", nameof(groupCode));
        SetLicensing(requiresSectorLicence, licensingAuthority, riskLevel);
        var now = DateTime.UtcNow;
        CreatedAtUtc = now;
        UpdatedAtUtc = now;
        IsActive = true;
    }

    /// <summary>Sets the sector-licence guidance shown when the activity is selected.</summary>
    public void UpdateLicensing(bool requiresSectorLicence, string? licensingAuthority, ActivityRiskLevel riskLevel)
    {
        SetLicensing(requiresSectorLicence, licensingAuthority, riskLevel);
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void Retire()
    {
        if (!IsActive)
            throw new InvalidOperationException($"Activity '{Code}' is already retired.");

        IsActive = false;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void Reactivate()
    {
        if (IsActive)
            throw new InvalidOperationException($"Activity '{Code}' is already active.");

        IsActive = true;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    private void SetCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Activity code must not be empty.", nameof(code));

        var trimmed = code.Trim().ToUpperInvariant();
        if (trimmed.Length > 20)
            throw new ArgumentException("Activity code must not exceed 20 characters.", nameof(code));

        Code = trimmed;
    }

    private void SetLicensing(bool requiresSectorLicence, string? licensingAuthority, ActivityRiskLevel riskLevel)
    {
        if (!Enum.IsDefined(riskLevel))
            throw new ArgumentException("Risk level is not valid.", nameof(riskLevel));

        RequiresSectorLicence = requiresSectorLicence;
        LicensingAuthority = requiresSectorLicence ? Guard.Optional(licensingAuthority, nameof(licensingAuthority), 200) : null;
        RiskLevel = riskLevel;
    }

    private void SetName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Activity name must not be empty.", nameof(name));

        var trimmed = name.Trim();
        if (trimmed.Length > 500)
            throw new ArgumentException("Activity name must not exceed 500 characters.", nameof(name));

        Name = trimmed;
    }
}
