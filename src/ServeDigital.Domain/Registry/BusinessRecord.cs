using ServeDigital.Domain.Common;

namespace ServeDigital.Domain.Registry;

/// <summary>
/// Aggregate root representing a registered business entity in the SERVE registry.
///
/// <para>
/// BusinessNumber is nullable because an approved numbering policy has not yet been confirmed.
/// It must not be assigned until the authoritative numbering format is validated.
/// See Doc 06 §7.2 and Doc 05 data-governance constraints.
/// </para>
///
/// <para>
/// Status transitions are enforced through explicit methods rather than direct property
/// assignment, to prevent invalid state changes from bypassing domain rules.
/// </para>
/// </summary>
public class BusinessRecord : AuditableEntity
{
    private readonly List<BusinessRecordHistory> _history = new();

    // ── Private constructor for EF Core ──────────────────────────────────────
    private BusinessRecord() { }

    // ── Factory method ────────────────────────────────────────────────────────

    /// <summary>
    /// Creates a new <see cref="BusinessRecord"/> in the <see cref="BusinessStatus.Draft"/> state.
    /// </summary>
    /// <param name="legalName">The validated legal name of the business. Must not be blank.</param>
    /// <param name="businessType">The legal-form classification.</param>
    /// <param name="createdByUserId">The authenticated user creating the record.</param>
    public static BusinessRecord Create(
        string legalName,
        BusinessType businessType,
        Guid createdByUserId)
    {
        if (string.IsNullOrWhiteSpace(legalName))
            throw new ArgumentException("Legal name must not be empty.", nameof(legalName));

        if (legalName.Length > 200)
            throw new ArgumentException("Legal name must not exceed 200 characters.", nameof(legalName));

        var now = DateTime.UtcNow;

        return new BusinessRecord
        {
            LegalName = legalName.Trim(),
            BusinessType = businessType,
            Status = BusinessStatus.Draft,
            BusinessNumber = null,           // Not assigned until numbering policy is confirmed
            CreatedAtUtc = now,
            CreatedByUserId = createdByUserId,
            UpdatedAtUtc = now,
            UpdatedByUserId = createdByUserId,
        };
    }

    // ── Properties ────────────────────────────────────────────────────────────

    /// <summary>
    /// Unique business identifier assigned under the approved numbering policy.
    /// Null until the policy is confirmed and the record has been processed.
    /// </summary>
    public string? BusinessNumber { get; private set; }

    /// <summary>
    /// The validated legal name of the business. Required; max 200 characters.
    /// </summary>
    public string LegalName { get; private set; } = string.Empty;

    /// <summary>
    /// The legal-form classification. Provisional — must not be treated as legally
    /// authoritative until the classification list is validated.
    /// </summary>
    public BusinessType BusinessType { get; private set; }

    /// <summary>
    /// The current controlled lifecycle status of the business record.
    /// </summary>
    public BusinessStatus Status { get; private set; }

    /// <summary>
    /// Material change history for this business record.
    /// </summary>
    public IReadOnlyCollection<BusinessRecordHistory> History => _history.AsReadOnly();

    // ── Domain behaviour ─────────────────────────────────────────────────────

    /// <summary>
    /// Updates the business details (legal name and/or business type) and appends history entries for changed fields.
    /// </summary>
    public void Update(
        string legalName,
        BusinessType businessType,
        Guid actorUserId,
        string? reason = null)
    {
        if (string.IsNullOrWhiteSpace(legalName))
            throw new ArgumentException("Legal name must not be empty.", nameof(legalName));

        if (legalName.Length > 200)
            throw new ArgumentException("Legal name must not exceed 200 characters.", nameof(legalName));

        var trimmedName = legalName.Trim();
        var now = DateTime.UtcNow;
        var hasChanged = false;

        if (!string.Equals(LegalName, trimmedName, StringComparison.Ordinal))
        {
            var oldName = LegalName;
            LegalName = trimmedName;
            _history.Add(new BusinessRecordHistory(
                Id,
                nameof(LegalName),
                oldName,
                LegalName,
                actorUserId,
                reason,
                now));
            hasChanged = true;
        }

        if (BusinessType != businessType)
        {
            var oldType = BusinessType;
            BusinessType = businessType;
            _history.Add(new BusinessRecordHistory(
                Id,
                nameof(BusinessType),
                oldType.ToString(),
                BusinessType.ToString(),
                actorUserId,
                reason,
                now));
            hasChanged = true;
        }

        if (hasChanged)
        {
            UpdatedAtUtc = now;
            UpdatedByUserId = actorUserId;
        }
    }

    /// <summary>
    /// Activates the business record (Draft or Suspended -> Active).
    /// </summary>
    public void Activate(Guid actorUserId)
    {
        if (Status == BusinessStatus.Active)
            throw new InvalidOperationException("Business record is already active.");

        if (Status != BusinessStatus.Draft && Status != BusinessStatus.Suspended)
            throw new InvalidOperationException($"Cannot activate a business record in '{Status}' status.");

        var oldStatus = Status;
        Status = BusinessStatus.Active;
        var now = DateTime.UtcNow;
        UpdatedAtUtc = now;
        UpdatedByUserId = actorUserId;

        _history.Add(new BusinessRecordHistory(
            Id,
            nameof(Status),
            oldStatus.ToString(),
            Status.ToString(),
            actorUserId,
            "Activated",
            now));
    }

    /// <summary>
    /// Suspends an active business record.
    /// </summary>
    public void Suspend(Guid actorUserId, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Suspension reason must not be empty.", nameof(reason));

        if (Status != BusinessStatus.Active)
            throw new InvalidOperationException($"Cannot suspend a business record in '{Status}' status.");

        var oldStatus = Status;
        Status = BusinessStatus.Suspended;
        var now = DateTime.UtcNow;
        UpdatedAtUtc = now;
        UpdatedByUserId = actorUserId;

        _history.Add(new BusinessRecordHistory(
            Id,
            nameof(Status),
            oldStatus.ToString(),
            Status.ToString(),
            actorUserId,
            reason.Trim(),
            now));
    }

    /// <summary>
    /// Revokes an active or suspended business record.
    /// </summary>
    public void Revoke(Guid actorUserId, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Revocation reason must not be empty.", nameof(reason));

        if (Status != BusinessStatus.Active && Status != BusinessStatus.Suspended)
            throw new InvalidOperationException($"Cannot revoke a business record in '{Status}' status.");

        var oldStatus = Status;
        Status = BusinessStatus.Revoked;
        var now = DateTime.UtcNow;
        UpdatedAtUtc = now;
        UpdatedByUserId = actorUserId;

        _history.Add(new BusinessRecordHistory(
            Id,
            nameof(Status),
            oldStatus.ToString(),
            Status.ToString(),
            actorUserId,
            reason.Trim(),
            now));
    }

    /// <summary>
    /// Updates the legal name of the business.
    /// </summary>
    public void UpdateLegalName(string legalName, Guid updatedByUserId)
    {
        if (string.IsNullOrWhiteSpace(legalName))
            throw new ArgumentException("Legal name must not be empty.", nameof(legalName));

        if (legalName.Length > 200)
            throw new ArgumentException("Legal name must not exceed 200 characters.", nameof(legalName));

        LegalName = legalName.Trim();
        UpdatedAtUtc = DateTime.UtcNow;
        UpdatedByUserId = updatedByUserId;
    }

    /// <summary>
    /// Assigns or updates the business number under the approved numbering policy.
    /// The caller is responsible for ensuring the number has been allocated through
    /// the authorised process.
    /// </summary>
    public void AssignBusinessNumber(string businessNumber, Guid updatedByUserId)
    {
        if (string.IsNullOrWhiteSpace(businessNumber))
            throw new ArgumentException("Business number must not be empty.", nameof(businessNumber));

        BusinessNumber = businessNumber.Trim();
        UpdatedAtUtc = DateTime.UtcNow;
        UpdatedByUserId = updatedByUserId;
    }
}
