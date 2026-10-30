using ServeDigital.Domain.Common;

namespace ServeDigital.Domain.Registry;

/// <summary>
/// A defined entry in SERVE's economic activity catalog (Doc 05 FR-027). Officers and
/// applicants select an activity from this catalog when capturing an application or
/// updating a business record's activities, rather than typing a code and description.
/// </summary>
public sealed class EconomicActivity : Entity
{
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    private EconomicActivity() { } // EF Core

    public EconomicActivity(string code, string name)
    {
        SetCode(code);
        SetName(name);
        var now = DateTime.UtcNow;
        CreatedAtUtc = now;
        UpdatedAtUtc = now;
        IsActive = true;
    }

    public void Update(string code, string name)
    {
        SetCode(code);
        SetName(name);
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
