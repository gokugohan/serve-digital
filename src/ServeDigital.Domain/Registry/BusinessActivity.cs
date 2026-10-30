using ServeDigital.Domain.Common;

namespace ServeDigital.Domain.Registry;

/// <summary>
/// Economic activity associated with a registered business (Doc 05 FR-027, Doc 06 §7.1).
/// Supports primary and secondary industry/activity classifications (e.g. CAE/ISIC).
/// </summary>
public sealed class BusinessActivity : Entity
{
    public Guid BusinessRecordId { get; private set; }
    public Guid EconomicActivityId { get; private set; }
    public string ActivityCode { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public bool IsPrimary { get; private set; }
    public DateTime StartDate { get; private set; }
    public DateTime? EndDate { get; private set; }
    public bool IsActive => EndDate is null || EndDate.Value > DateTime.UtcNow;

    private BusinessActivity() { } // EF Core

    /// <summary>
    /// Creates a business activity from a catalog <see cref="EconomicActivity"/>. The code and
    /// description are copied at the time of selection so the historical record is stable even
    /// if the catalog entry is later edited.
    /// </summary>
    public BusinessActivity(
        Guid businessRecordId,
        Guid economicActivityId,
        string activityCode,
        string description,
        bool isPrimary,
        DateTime startDate)
    {
        if (businessRecordId == Guid.Empty)
            throw new ArgumentException("Business record ID must not be empty.", nameof(businessRecordId));

        if (economicActivityId == Guid.Empty)
            throw new ArgumentException("An economic activity must be selected.", nameof(economicActivityId));

        if (string.IsNullOrWhiteSpace(activityCode))
            throw new ArgumentException("Activity code must not be empty.", nameof(activityCode));

        var trimmedCode = activityCode.Trim().ToUpperInvariant();
        if (trimmedCode.Length > 20)
            throw new ArgumentException("Activity code must not exceed 20 characters.", nameof(activityCode));

        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException("Activity description must not be empty.", nameof(description));

        var trimmedDesc = description.Trim();
        if (trimmedDesc.Length > 500)
            throw new ArgumentException("Activity description must not exceed 500 characters.", nameof(description));

        Id = Guid.NewGuid();
        BusinessRecordId = businessRecordId;
        EconomicActivityId = economicActivityId;
        ActivityCode = trimmedCode;
        Description = trimmedDesc;
        IsPrimary = isPrimary;
        StartDate = startDate;
    }

    public void EndActivity(DateTime endDate)
    {
        if (endDate < StartDate)
            throw new ArgumentException("End date cannot be earlier than start date.", nameof(endDate));

        EndDate = endDate;
    }

    public void SetPrimary(bool isPrimary)
    {
        IsPrimary = isPrimary;
    }
}
