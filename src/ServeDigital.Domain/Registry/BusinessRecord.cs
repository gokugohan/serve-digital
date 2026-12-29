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
    private readonly List<BusinessActivity> _activities = new();
    private readonly List<BusinessRepresentative> _representatives = new();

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
    /// Expiration timestamp for renewable business registrations (Doc 05 FR-026).
    /// </summary>
    public DateTime? ExpirationDateUtc { get; private set; }

    /// <summary>
    /// Timestamp of most recent registration renewal.
    /// </summary>
    public DateTime? LastRenewedAtUtc { get; private set; }

    /// <summary>
    /// Taxpayer Identification Number issued by the tax authority (ATTL) after registration. SERVE does not
    /// issue it; staff record it once the business provides it.
    /// </summary>
    public string? TaxIdentificationNumber { get; private set; }

    public void SetTaxIdentificationNumber(string tin, Guid actorUserId)
    {
        var trimmed = Guard.Required(tin, nameof(tin), 30).ToUpperInvariant();
        if (!trimmed.All(c => char.IsLetterOrDigit(c) || c is '-' or '/'))
            throw new ArgumentException("A TIN may only contain letters, digits, hyphens and slashes.", nameof(tin));

        var previous = TaxIdentificationNumber;
        TaxIdentificationNumber = trimmed;
        var now = DateTime.UtcNow;
        UpdatedAtUtc = now;
        UpdatedByUserId = actorUserId;
        _history.Add(new BusinessRecordHistory(Id, "TaxIdentificationNumber", previous, trimmed, actorUserId, "TIN recorded", now));
    }

    /// <summary>Share capital in USD, for legal forms that have one.</summary>
    public decimal? ShareCapital { get; private set; }

    /// <summary>Sets the share capital, recording the change in history.</summary>
    public void SetShareCapital(decimal shareCapital, Guid actorUserId, string? reason = null)
    {
        if (shareCapital <= 0)
            throw new ArgumentException("Share capital must be greater than zero.", nameof(shareCapital));

        var previous = ShareCapital?.ToString("N2");
        ShareCapital = shareCapital;
        var now = DateTime.UtcNow;
        UpdatedAtUtc = now;
        UpdatedByUserId = actorUserId;
        _history.Add(new BusinessRecordHistory(Id, nameof(ShareCapital), previous, shareCapital.ToString("N2"), actorUserId, reason ?? "Share capital set", now));
    }

    /// <summary>
    /// Replaces the share capital and who holds it, following the rules of the current legal form. Everyone not
    /// listed holds none afterwards; <paramref name="shareCapital"/> is null for a legal form without capital.
    /// </summary>
    public void ChangeCapital(
        decimal? shareCapital, IReadOnlyDictionary<Guid, decimal> contributions, Guid actorUserId, string? reason = null)
    {
        if (!CapitalRules.HasCapital(BusinessType) && (shareCapital is not null || contributions.Count > 0))
            throw new InvalidOperationException("This legal form has no share capital.");
        var problems = CapitalRules.Problems(BusinessType, shareCapital, contributions.Values.ToList()).ToList();
        if (problems.Count > 0)
            throw new InvalidOperationException($"The new share capital needs {string.Join(", ", problems)}.");
        var people = _representatives.Where(r => r.IsActive).ToList();
        if (contributions.Keys.Any(id => people.All(p => p.Id != id)))
            throw new InvalidOperationException("Someone listed with a contribution is no longer an owner or representative of this business.");

        string? Holders() => people.Any(p => p.CapitalContribution is not null)
            ? string.Join("; ", people.Where(p => p.CapitalContribution is not null).Select(p => $"{p.FullName}: {p.CapitalContribution:N2}"))
            : null;

        var now = DateTime.UtcNow;
        var (oldCapital, oldHolders) = (ShareCapital, Holders());
        ShareCapital = shareCapital;
        foreach (var person in people)
            person.SetCapitalContribution(contributions.TryGetValue(person.Id, out var amount) ? amount : null);

        if (oldCapital != ShareCapital)
            _history.Add(new BusinessRecordHistory(
                Id, nameof(ShareCapital), oldCapital?.ToString("N2"), ShareCapital?.ToString("N2"), actorUserId, reason, now));
        if (oldHolders != Holders())
            _history.Add(new BusinessRecordHistory(Id, "CapitalContributions", oldHolders, Holders(), actorUserId, reason, now));
        UpdatedAtUtc = now;
        UpdatedByUserId = actorUserId;
    }

    /// <summary>National or foreign business; null for records created before SERVE_F_1-3 was captured.</summary>
    public BusinessOrigin? Origin { get; private set; }
    public string? ContactPhone { get; private set; }
    public string? ContactEmail { get; private set; }

    /// <summary>Sets the business's origin and contact details, recording the change in history.</summary>
    public void SetParticulars(BusinessOrigin origin, string? contactPhone, string? contactEmail, Guid actorUserId, string? reason = null)
    {
        if (!Enum.IsDefined(origin))
            throw new ArgumentException("Business origin is not valid.", nameof(origin));

        var previous = Origin is null ? null : $"{Origin}; {ContactPhone}; {ContactEmail}";
        Origin = origin;
        ContactPhone = Guard.Optional(contactPhone, nameof(contactPhone), 50);
        ContactEmail = Guard.Optional(contactEmail, nameof(contactEmail), 256);
        var now = DateTime.UtcNow;
        UpdatedAtUtc = now;
        UpdatedByUserId = actorUserId;
        _history.Add(new BusinessRecordHistory(
            Id, "Particulars", previous, $"{Origin}; {ContactPhone}; {ContactEmail}", actorUserId, reason ?? "Business particulars set", now));
    }

    /// <summary>Registered business address. Null for records created before addresses were captured.</summary>
    public BusinessAddress? RegisteredAddress { get; private set; }

    /// <summary>Sets or changes the registered address, recording the change in history.</summary>
    public void SetRegisteredAddress(BusinessAddress address, Guid actorUserId, string? reason = null)
    {
        ArgumentNullException.ThrowIfNull(address);
        if (Status == BusinessStatus.Revoked || Status == BusinessStatus.Archived)
            throw new InvalidOperationException($"Cannot change the address of a business in '{Status}' status.");

        var previous = RegisteredAddress?.ToString();
        RegisteredAddress = address;
        var now = DateTime.UtcNow;
        UpdatedAtUtc = now;
        UpdatedByUserId = actorUserId;
        _history.Add(new BusinessRecordHistory(Id, "RegisteredAddress", previous, address.ToString(), actorUserId, reason ?? "Registered address set", now));
    }

    /// <summary>
    /// Material change history for this business record.
    /// </summary>
    public IReadOnlyCollection<BusinessRecordHistory> History => _history.AsReadOnly();

    /// <summary>
    /// Associated economic activities (Doc 05 FR-027).
    /// </summary>
    public IReadOnlyCollection<BusinessActivity> Activities => _activities.AsReadOnly();

    /// <summary>
    /// Authorized business representatives and power of attorney holders (Doc 05 FR-028).
    /// </summary>
    public IReadOnlyCollection<BusinessRepresentative> Representatives => _representatives.AsReadOnly();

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

    /// <summary>When the certificate was collected and the commencement declaration signed.</summary>
    public DateTime? CommencementDeclaredAtUtc { get; private set; }

    /// <summary>The person who collected the certificate and signed the commencement declaration.</summary>
    public string? CommencementDeclaredBy { get; private set; }

    /// <summary>
    /// Records collection of the registration certificate and the signed declaration of commencement of
    /// economic activity, then activates the business. The business may only carry out the activities
    /// listed on the declaration (DL 34/2017 as amended by DL 83/2022).
    /// </summary>
    public void DeclareCommencement(string signedBy, Guid actorUserId)
    {
        if (Status != BusinessStatus.Draft)
            throw new InvalidOperationException($"Commencement can only be declared for a business being set up, not one in '{Status}' status.");

        var declared = _activities.Where(a => a.IsActive).OrderByDescending(a => a.IsPrimary).ToList();
        if (declared.Count == 0)
            throw new InvalidOperationException("The commencement declaration must list at least one economic activity.");

        CommencementDeclaredBy = Guard.Required(signedBy, nameof(signedBy), 200);
        CommencementDeclaredAtUtc = DateTime.UtcNow;

        _history.Add(new BusinessRecordHistory(
            Id,
            "CommencementDeclared",
            null,
            string.Join("; ", declared.Select(a => $"{a.ActivityCode} - {a.Description}")),
            actorUserId,
            $"Certificate collected and commencement declaration signed by {CommencementDeclaredBy}",
            CommencementDeclaredAtUtc.Value));

        Activate(actorUserId);
    }

    /// <summary>
    /// Activates the business record. A new business (Draft) needs its commencement declared first
    /// (<see cref="DeclareCommencement"/>); a suspended business can be reactivated directly.
    /// </summary>
    public void Activate(Guid actorUserId)
    {
        if (Status == BusinessStatus.Active)
            throw new InvalidOperationException("Business record is already active.");

        if (Status != BusinessStatus.Draft && Status != BusinessStatus.Suspended)
            throw new InvalidOperationException($"Cannot activate a business record in '{Status}' status.");

        if (Status == BusinessStatus.Draft && CommencementDeclaredAtUtc is null)
            throw new InvalidOperationException(
                "Record the certificate collection and the signed commencement declaration before activating a new business.");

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

    /// <summary>
    /// Adds an economic activity to the business record (Doc 05 FR-027).
    /// </summary>
    public BusinessActivity AddActivity(
        Guid economicActivityId,
        string activityCode,
        string description,
        bool isPrimary,
        DateTime startDate,
        Guid actorUserId)
    {
        if (Status == BusinessStatus.Revoked || Status == BusinessStatus.Archived)
            throw new InvalidOperationException($"Cannot add an activity to a business in '{Status}' status.");

        if (isPrimary)
        {
            foreach (var act in _activities.Where(a => a.IsActive))
            {
                act.SetPrimary(false);
            }
        }

        var activity = new BusinessActivity(Id, economicActivityId, activityCode, description, isPrimary, startDate);
        _activities.Add(activity);

        var now = DateTime.UtcNow;
        UpdatedAtUtc = now;
        UpdatedByUserId = actorUserId;

        _history.Add(new BusinessRecordHistory(
            Id,
            "ActivityAdded",
            null,
            $"{activity.ActivityCode} - {activity.Description} (Primary: {activity.IsPrimary})",
            actorUserId,
            "Economic activity added",
            now));

        return activity;
    }

    /// <summary>
    /// Ends an economic activity on the business record (Doc 05 FR-027).
    /// </summary>
    public void RemoveActivity(Guid activityId, DateTime endDate, Guid actorUserId)
    {
        var activity = _activities.FirstOrDefault(a => a.Id == activityId)
            ?? throw new KeyNotFoundException($"Business activity '{activityId}' was not found.");

        activity.EndActivity(endDate);

        var now = DateTime.UtcNow;
        UpdatedAtUtc = now;
        UpdatedByUserId = actorUserId;

        _history.Add(new BusinessRecordHistory(
            Id,
            "ActivityRemoved",
            $"{activity.ActivityCode} - {activity.Description}",
            $"Ended on {endDate:yyyy-MM-dd}",
            actorUserId,
            "Economic activity ended",
            now));
    }

    /// <summary>
    /// When the primary activity has been ended and no other was named, the longest-standing remaining
    /// activity becomes the primary one.
    /// </summary>
    public void EnsurePrimaryActivity(Guid actorUserId)
    {
        var active = _activities.Where(a => a.IsActive).ToList();
        if (active.Count == 0 || active.Any(a => a.IsPrimary)) return;

        var promoted = active.OrderBy(a => a.StartDate).ThenBy(a => a.ActivityCode, StringComparer.Ordinal).First();
        promoted.SetPrimary(true);
        _history.Add(new BusinessRecordHistory(
            Id,
            "PrimaryActivity",
            null,
            $"{promoted.ActivityCode} - {promoted.Description}",
            actorUserId,
            "Became the primary activity because the previous one ended",
            DateTime.UtcNow));
    }

    /// <summary>
    /// Adds an authorized representative or power of attorney holder (Doc 05 FR-028).
    /// </summary>
    public BusinessRepresentative AddRepresentative(
        string fullName,
        string identificationNumber,
        string role,
        DateTime appointedDate,
        string? notes,
        Guid actorUserId,
        decimal? capitalContribution = null,
        RepresentativeParticulars? particulars = null)
    {
        if (Status == BusinessStatus.Revoked || Status == BusinessStatus.Archived)
            throw new InvalidOperationException($"Cannot add a representative to a business in '{Status}' status.");

        var rep = new BusinessRepresentative(
            Id, fullName, identificationNumber, role, appointedDate, notes, capitalContribution, particulars);
        _representatives.Add(rep);

        var now = DateTime.UtcNow;
        UpdatedAtUtc = now;
        UpdatedByUserId = actorUserId;

        _history.Add(new BusinessRecordHistory(
            Id,
            "RepresentativeAdded",
            null,
            $"{rep.FullName} ({rep.Role})",
            actorUserId,
            "Representative added",
            now));

        return rep;
    }

    /// <summary>
    /// Revokes an authorized representative (Doc 05 FR-028).
    /// </summary>
    public void RevokeRepresentative(Guid representativeId, DateTime revokedDate, string? reason, Guid actorUserId)
    {
        var rep = _representatives.FirstOrDefault(r => r.Id == representativeId)
            ?? throw new KeyNotFoundException($"Representative '{representativeId}' was not found.");

        rep.Revoke(revokedDate, reason);

        var now = DateTime.UtcNow;
        UpdatedAtUtc = now;
        UpdatedByUserId = actorUserId;

        _history.Add(new BusinessRecordHistory(
            Id,
            "RepresentativeRevoked",
            $"{rep.FullName} ({rep.Role})",
            $"Revoked on {revokedDate:yyyy-MM-dd}",
            actorUserId,
            reason ?? "Representative revoked",
            now));
    }

    /// <summary>
    /// Renews an active or suspended business registration, extending its validity period (Doc 05 FR-026).
    /// A suspended business stays suspended.
    /// </summary>
    public void Renew(int renewalPeriodYears, Guid actorUserId, string? notes = null)
    {
        if (renewalPeriodYears <= 0 || renewalPeriodYears > 10)
            throw new ArgumentException("Renewal period must be between 1 and 10 years.", nameof(renewalPeriodYears));

        if (Status != BusinessStatus.Active && Status != BusinessStatus.Suspended)
            throw new InvalidOperationException($"Cannot renew a business in '{Status}' status.");

        var now = DateTime.UtcNow;
        var baseDate = ExpirationDateUtc.HasValue && ExpirationDateUtc.Value > now
            ? ExpirationDateUtc.Value
            : now;

        var oldExpiry = ExpirationDateUtc;
        ExpirationDateUtc = baseDate.AddYears(renewalPeriodYears);
        LastRenewedAtUtc = now;

        // A suspension is only lifted by its own decision (Activate), never as a side effect of renewing
        UpdatedAtUtc = now;
        UpdatedByUserId = actorUserId;

        _history.Add(new BusinessRecordHistory(
            Id,
            "Renewal",
            oldExpiry?.ToString("yyyy-MM-dd HH:mm:ss") ?? "None",
            ExpirationDateUtc.Value.ToString("yyyy-MM-dd HH:mm:ss"),
            actorUserId,
            notes ?? $"Renewed for {renewalPeriodYears} year(s)",
            now));
    }
}
