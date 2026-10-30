using ServeDigital.Domain.Common;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Domain.CaseManagement;

/// <summary>
/// Aggregate root representing an administrative case (e.g., initial business registration).
/// Enforces TO-BE Process 01, Doc 05 Section 5.3, and Doc 06 Section 7.3.
/// </summary>
public sealed class RegistrationCase : AuditableEntity
{
    private readonly List<CaseStatusHistory> _statusHistory = [];
    private readonly List<CaseAssignment> _assignments = [];
    private readonly List<CompletenessReview> _completenessReviews = [];
    private readonly List<CorrectionRequest> _correctionRequests = [];
    private readonly List<ReviewRecord> _reviews = [];
    private readonly List<DecisionRecord> _decisions = [];
    private readonly List<ProposedActivity> _proposedActivities = [];
    private readonly List<ProposedPerson> _proposedPeople = [];

    public string CaseReference { get; private set; } = string.Empty;
    public CaseType CaseType { get; private set; }
    public CaseStatus Status { get; private set; }
    public Guid ApplicantId { get; private set; }
    public Guid? AssignedToUserId { get; private set; }
    public Guid? BusinessRecordId { get; private set; }
    public string LegalName { get; private set; } = string.Empty;
    public BusinessType BusinessType { get; private set; }
    public DateTime? SubmittedAtUtc { get; private set; }
    public string? ChangeReason { get; private set; }
    public IntakeChannel IntakeChannel { get; private set; } = IntakeChannel.Online;
    /// <summary>Number of the receipt SERVE issues for a complete submission; kept across resubmissions.</summary>
    public string? ReceiptNumber { get; private set; }
    /// <summary>
    /// When the outcome can be collected: the legal processing limit after the latest submission. It is also
    /// SERVE's deadline for deciding the application.
    /// </summary>
    public DateTime? CollectionDueAtUtc { get; private set; }
    /// <summary>When staff were alerted that the application passed its deadline; cleared on resubmission.</summary>
    public DateTime? OverdueNotifiedAtUtc { get; private set; }

    /// <summary>Statuses in which SERVE, not the applicant, must act; only these count against the deadline.</summary>
    public static readonly CaseStatus[] WithServeStatuses =
        [CaseStatus.Submitted, CaseStatus.CompletenessCheck, CaseStatus.InReview, CaseStatus.AwaitingDecision];

    /// <summary>SERVE holds the application and its processing deadline has passed.</summary>
    public bool IsOverdueAt(DateTime utcNow) =>
        CollectionDueAtUtc < utcNow && WithServeStatuses.Contains(Status);

    public void MarkOverdueNotified(DateTime utcNow) => OverdueNotifiedAtUtc = utcNow;

    /// <summary>
    /// Standing against the processing deadline: "OnTime" or "Late" once decided; "Overdue", "DueSoon"
    /// (within a day) or "OnTrack" while SERVE holds it; null when there is no deadline or the applicant must act.
    /// </summary>
    public static string? DeadlineState(CaseStatus status, DateTime? dueAtUtc, DateTime? decidedAtUtc, DateTime utcNow)
    {
        if (dueAtUtc is null) return null;
        if (decidedAtUtc is not null && status is CaseStatus.Approved or CaseStatus.Rejected or CaseStatus.Closed)
            return decidedAtUtc <= dueAtUtc ? "OnTime" : "Late";
        if (WithServeStatuses.Contains(status))
            return dueAtUtc < utcNow ? "Overdue" : dueAtUtc < utcNow.AddDays(1) ? "DueSoon" : "OnTrack";
        return null;
    }
    public ApplicantDetails? Applicant { get; private set; }
    public BusinessAddress? Address { get; private set; }
    /// <summary>Share capital of the proposed company, in USD; null for legal forms without one.</summary>
    public decimal? ShareCapital { get; private set; }
    /// <summary>Origin, contact and statute details of the proposed business; null for older applications.</summary>
    public BusinessParticulars? BusinessParticulars { get; private set; }
    public IReadOnlyCollection<ProposedActivity> ProposedActivities => _proposedActivities.AsReadOnly();
    public IReadOnlyCollection<ProposedPerson> ProposedPeople => _proposedPeople.AsReadOnly();

    public IReadOnlyCollection<CaseStatusHistory> StatusHistory => _statusHistory.AsReadOnly();
    public IReadOnlyCollection<CaseAssignment> Assignments => _assignments.AsReadOnly();
    public IReadOnlyCollection<CompletenessReview> CompletenessReviews => _completenessReviews.AsReadOnly();
    public IReadOnlyCollection<CorrectionRequest> CorrectionRequests => _correctionRequests.AsReadOnly();
    public IReadOnlyCollection<ReviewRecord> Reviews => _reviews.AsReadOnly();
    public IReadOnlyCollection<DecisionRecord> Decisions => _decisions.AsReadOnly();

    private RegistrationCase() { } // EF Core

    /// <summary>
    /// Factory method to create a new registration case in Draft status.
    /// </summary>
    public static RegistrationCase Create(
        string legalName,
        BusinessType businessType,
        Guid applicantId,
        string caseReference)
    {
        if (string.IsNullOrWhiteSpace(legalName))
            throw new ArgumentException("Proposed legal name must not be empty.", nameof(legalName));

        var trimmedName = legalName.Trim();
        if (trimmedName.Length > 200)
            throw new ArgumentException("Proposed legal name must not exceed 200 characters.", nameof(legalName));

        if (string.IsNullOrWhiteSpace(caseReference))
            throw new ArgumentException("Case reference must not be empty.", nameof(caseReference));

        if (applicantId == Guid.Empty)
            throw new ArgumentException("Applicant ID must not be empty.", nameof(applicantId));

        var registrationCase = new RegistrationCase
        {
            Id = Guid.NewGuid(),
            CaseReference = caseReference.Trim().ToUpperInvariant(),
            CaseType = CaseType.NewRegistration,
            Status = CaseStatus.Draft,
            ApplicantId = applicantId,
            LegalName = trimmedName,
            BusinessType = businessType,
            CreatedAtUtc = DateTime.UtcNow,
            CreatedByUserId = applicantId,
            UpdatedAtUtc = DateTime.UtcNow,
            UpdatedByUserId = applicantId
        };

        registrationCase._statusHistory.Add(new CaseStatusHistory(
            registrationCase.Id,
            fromStatus: CaseStatus.Draft,
            toStatus: CaseStatus.Draft,
            changedByUserId: applicantId,
            reason: "Draft case initiated"));

        return registrationCase;
    }

    /// <summary>
    /// Factory method for an application captured by an officer at a SERVE office. The officer is
    /// recorded as creator; the person applying is held in <see cref="Applicant"/>.
    /// </summary>
    public static RegistrationCase CreateAtCounter(
        string legalName,
        BusinessType businessType,
        ApplicantDetails applicant,
        BusinessAddress address,
        IEnumerable<ProposedActivity> activities,
        IEnumerable<ProposedPerson> people,
        Guid intakeOfficerId,
        string caseReference,
        decimal? shareCapital = null,
        BusinessParticulars? particulars = null)
    {
        var registrationCase = Create(legalName, businessType, intakeOfficerId, caseReference);
        registrationCase.IntakeChannel = IntakeChannel.Counter;
        registrationCase.UpdateApplication(
            legalName, businessType, applicant, address, activities, people, intakeOfficerId, shareCapital, particulars);
        registrationCase._statusHistory[0] = new CaseStatusHistory(
            registrationCase.Id,
            fromStatus: CaseStatus.Draft,
            toStatus: CaseStatus.Draft,
            changedByUserId: intakeOfficerId,
            reason: $"Application captured at SERVE office for {applicant.FullName}");
        return registrationCase;
    }

    /// <summary>
    /// Factory method to create an amendment case for an existing registered business (Doc 05 FR-025).
    /// </summary>
    public static RegistrationCase CreateAmendment(
        Guid businessRecordId,
        string proposedLegalName,
        BusinessType proposedBusinessType,
        Guid applicantId,
        string caseReference,
        string changeReason)
    {
        if (businessRecordId == Guid.Empty)
            throw new ArgumentException("Business record ID must not be empty.", nameof(businessRecordId));

        if (string.IsNullOrWhiteSpace(proposedLegalName))
            throw new ArgumentException("Proposed legal name must not be empty.", nameof(proposedLegalName));

        var trimmedName = proposedLegalName.Trim();
        if (trimmedName.Length > 200)
            throw new ArgumentException("Proposed legal name must not exceed 200 characters.", nameof(proposedLegalName));

        if (string.IsNullOrWhiteSpace(caseReference))
            throw new ArgumentException("Case reference must not be empty.", nameof(caseReference));

        if (applicantId == Guid.Empty)
            throw new ArgumentException("Applicant ID must not be empty.", nameof(applicantId));

        if (string.IsNullOrWhiteSpace(changeReason))
            throw new ArgumentException("Change reason must not be empty.", nameof(changeReason));

        var registrationCase = new RegistrationCase
        {
            Id = Guid.NewGuid(),
            CaseReference = caseReference.Trim().ToUpperInvariant(),
            CaseType = CaseType.Amendment,
            Status = CaseStatus.Draft,
            ApplicantId = applicantId,
            BusinessRecordId = businessRecordId,
            LegalName = trimmedName,
            BusinessType = proposedBusinessType,
            ChangeReason = changeReason.Trim(),
            CreatedAtUtc = DateTime.UtcNow,
            CreatedByUserId = applicantId,
            UpdatedAtUtc = DateTime.UtcNow,
            UpdatedByUserId = applicantId
        };

        registrationCase._statusHistory.Add(new CaseStatusHistory(
            registrationCase.Id,
            fromStatus: CaseStatus.Draft,
            toStatus: CaseStatus.Draft,
            changedByUserId: applicantId,
            reason: $"Amendment draft initiated: {changeReason.Trim()}"));

        return registrationCase;
    }

    /// <summary>
    /// Factory method to create a renewal case for an existing registered business (Doc 05 FR-026).
    /// </summary>
    public static RegistrationCase CreateRenewal(
        Guid businessRecordId,
        string legalName,
        BusinessType businessType,
        Guid applicantId,
        string caseReference,
        string? notes = null)
    {
        if (businessRecordId == Guid.Empty)
            throw new ArgumentException("Business record ID must not be empty.", nameof(businessRecordId));

        if (string.IsNullOrWhiteSpace(legalName))
            throw new ArgumentException("Legal name must not be empty.", nameof(legalName));

        if (string.IsNullOrWhiteSpace(caseReference))
            throw new ArgumentException("Case reference must not be empty.", nameof(caseReference));

        if (applicantId == Guid.Empty)
            throw new ArgumentException("Applicant ID must not be empty.", nameof(applicantId));

        var registrationCase = new RegistrationCase
        {
            Id = Guid.NewGuid(),
            CaseReference = caseReference.Trim().ToUpperInvariant(),
            CaseType = CaseType.Renewal,
            Status = CaseStatus.Draft,
            ApplicantId = applicantId,
            BusinessRecordId = businessRecordId,
            LegalName = legalName.Trim(),
            BusinessType = businessType,
            ChangeReason = notes?.Trim(),
            CreatedAtUtc = DateTime.UtcNow,
            CreatedByUserId = applicantId,
            UpdatedAtUtc = DateTime.UtcNow,
            UpdatedByUserId = applicantId
        };

        registrationCase._statusHistory.Add(new CaseStatusHistory(
            registrationCase.Id,
            fromStatus: CaseStatus.Draft,
            toStatus: CaseStatus.Draft,
            changedByUserId: applicantId,
            reason: "Renewal draft initiated"));

        return registrationCase;
    }

    /// <summary>
    /// Factory method for a request to add economic activities to a registered business (SERVE_F_1-14).
    /// The activities are copied from the catalog by the caller and added to the business on approval.
    /// </summary>
    public static RegistrationCase CreateActivityAddition(
        Guid businessRecordId,
        string legalName,
        BusinessType businessType,
        IEnumerable<ProposedActivity> activities,
        Guid applicantId,
        string caseReference,
        string? notes = null)
    {
        var activityList = activities.ToList();
        if (activityList.Count == 0)
            throw new ArgumentException("Select at least one activity to add.", nameof(activities));
        if (activityList.Count(a => a.IsPrimary) > 1)
            throw new ArgumentException("Only one activity can be the primary activity.", nameof(activities));

        var registrationCase = CreateRenewal(businessRecordId, legalName, businessType, applicantId, caseReference, notes);
        registrationCase.CaseType = CaseType.ActivityAddition;
        registrationCase._proposedActivities.AddRange(activityList);
        registrationCase._statusHistory[0] = new CaseStatusHistory(
            registrationCase.Id,
            fromStatus: CaseStatus.Draft,
            toStatus: CaseStatus.Draft,
            changedByUserId: applicantId,
            reason: $"Request to add {activityList.Count} business {(activityList.Count == 1 ? "activity" : "activities")} initiated");
        return registrationCase;
    }

    /// <summary>
    /// Issues the receipt for a complete submission: the number is assigned once, and the collection date
    /// is set to the legal processing limit counted from this submission.
    /// </summary>
    public void IssueReceipt(string receiptNumber, DateTime submittedAtUtc)
    {
        if (Status != CaseStatus.Submitted)
            throw new InvalidOperationException("A receipt is only issued for a submitted application.");

        ReceiptNumber ??= Guard.Required(receiptNumber, nameof(receiptNumber), 30);
        CollectionDueAtUtc = WorkingDays.Add(submittedAtUtc, WorkingDays.RegistrationProcessingLimit);
        OverdueNotifiedAtUtc = null;
    }

    /// <summary>
    /// Updates draft case details. Can only be done in Draft status.
    /// </summary>
    public void UpdateDraft(string legalName, BusinessType businessType, Guid actorUserId)
    {
        EnsureStatus(CaseStatus.Draft, "Draft can only be updated when in Draft status.");

        if (string.IsNullOrWhiteSpace(legalName))
            throw new ArgumentException("Proposed legal name must not be empty.", nameof(legalName));

        var trimmed = legalName.Trim();
        if (trimmed.Length > 200)
            throw new ArgumentException("Proposed legal name must not exceed 200 characters.", nameof(legalName));

        LegalName = trimmed;
        BusinessType = businessType;
        UpdatedAtUtc = DateTime.UtcNow;
        UpdatedByUserId = actorUserId;
    }

    /// <summary>
    /// Replaces the captured application details (applicant, business, address, activities, people).
    /// Permitted while the case is a draft or has been returned for correction.
    /// </summary>
    public void UpdateApplication(
        string legalName,
        BusinessType businessType,
        ApplicantDetails applicant,
        BusinessAddress address,
        IEnumerable<ProposedActivity> activities,
        IEnumerable<ProposedPerson> people,
        Guid actorUserId,
        decimal? shareCapital = null,
        BusinessParticulars? particulars = null)
    {
        if (CaseType != CaseType.NewRegistration)
            throw new InvalidOperationException("Application details are only captured for new registrations.");

        if (Status != CaseStatus.Draft && Status != CaseStatus.ReturnedForCorrection)
            throw new InvalidOperationException($"Application details cannot be changed when the case is '{Status}'.");

        if (string.IsNullOrWhiteSpace(legalName))
            throw new ArgumentException("Proposed legal name must not be empty.", nameof(legalName));
        var trimmed = legalName.Trim();
        if (trimmed.Length > 200)
            throw new ArgumentException("Proposed legal name must not exceed 200 characters.", nameof(legalName));

        var activityList = activities.ToList();
        if (activityList.Count(a => a.IsPrimary) > 1)
            throw new ArgumentException("Only one activity can be the primary activity.", nameof(activities));

        if (shareCapital <= 0)
            throw new ArgumentException("Share capital must be greater than zero.", nameof(shareCapital));

        LegalName = trimmed;
        ShareCapital = shareCapital;
        BusinessParticulars = particulars;
        BusinessType = businessType;
        Applicant = applicant ?? throw new ArgumentNullException(nameof(applicant));
        Address = address ?? throw new ArgumentNullException(nameof(address));
        _proposedActivities.Clear();
        _proposedActivities.AddRange(activityList);
        _proposedPeople.Clear();
        _proposedPeople.AddRange(people);
        UpdatedAtUtc = DateTime.UtcNow;
        UpdatedByUserId = actorUserId;
    }

    /// <summary>What a counter application still lacks before it can be submitted.</summary>
    public IReadOnlyList<string> MissingApplicationDetails()
    {
        var missing = new List<string>();
        if (Applicant is null) missing.Add("applicant details");
        if (Address is null) missing.Add("business address");
        if (_proposedActivities.Count == 0) missing.Add("at least one business activity");
        else if (!_proposedActivities.Any(a => a.IsPrimary)) missing.Add("a primary business activity");
        if (_proposedPeople.Count == 0) missing.Add("at least one owner or representative");
        missing.AddRange(MissingCapitalDetails());
        return missing;
    }

    /// <summary>
    /// Share capital rules by legal form (Company Law 10/2017). Provisional: minimum and maximum amounts are
    /// not enforced until SERVE confirms them.
    /// </summary>
    private IEnumerable<string> MissingCapitalDetails()
    {
        var (needsCapital, minOwners) = BusinessType switch
        {
            BusinessType.SingleShareholderCompany => (true, 1),
            BusinessType.LimitedLiabilityCompany => (true, 2),
            BusinessType.JointStockCompany or BusinessType.StateOwnedEnterprise => (true, 1),
            _ => (false, 0),
        };
        if (!needsCapital) yield break;

        if (ShareCapital is null)
        {
            yield return "the share capital";
            yield break;
        }

        var owners = _proposedPeople.Where(p => p.CapitalContribution is not null).ToList();
        if (BusinessType == BusinessType.SingleShareholderCompany && owners.Count != 1)
            yield return "exactly one shareholder with a capital contribution";
        else if (owners.Count < minOwners)
            yield return minOwners == 1
                ? "at least one shareholder with a capital contribution"
                : $"at least {minOwners} shareholders with a capital contribution";

        if (owners.Count > 0 && owners.Sum(p => p.CapitalContribution!.Value) != ShareCapital)
            yield return $"capital contributions that add up to the share capital of {ShareCapital:N2}";
    }

    /// <summary>
    /// Submits the case for formal intake and review.
    /// Permitted from Draft or ReturnedForCorrection.
    /// </summary>
    public void Submit(Guid actorUserId)
    {
        if (Status != CaseStatus.Draft && Status != CaseStatus.ReturnedForCorrection)
            throw new InvalidOperationException($"Cannot submit a case in '{Status}' status.");

        if (string.IsNullOrWhiteSpace(LegalName))
            throw new InvalidOperationException("Cannot submit a case without a valid legal name.");

        // Doc 05 FR-015: counter applications must carry the full application before submission
        if (IntakeChannel == IntakeChannel.Counter && CaseType == CaseType.NewRegistration)
        {
            var missing = MissingApplicationDetails();
            if (missing.Count > 0)
                throw new InvalidOperationException($"The application is incomplete: {string.Join(", ", missing)}.");
        }

        var fromStatus = Status;
        Status = CaseStatus.Submitted;
        SubmittedAtUtc = DateTime.UtcNow;
        UpdatedAtUtc = DateTime.UtcNow;
        UpdatedByUserId = actorUserId;

        _statusHistory.Add(new CaseStatusHistory(
            Id,
            fromStatus,
            CaseStatus.Submitted,
            actorUserId,
            fromStatus == CaseStatus.ReturnedForCorrection ? "Resubmitted after correction" : "Formal submission"));
    }

    /// <summary>
    /// Assigns or reassigns the case to an officer.
    /// </summary>
    public void Assign(Guid officerUserId, Guid assignedByUserId, string? notes = null)
    {
        if (Status == CaseStatus.Closed)
            throw new InvalidOperationException("Cannot assign a closed case.");

        if (officerUserId == Guid.Empty)
            throw new ArgumentException("Assigned officer ID must not be empty.", nameof(officerUserId));

        AssignedToUserId = officerUserId;
        UpdatedAtUtc = DateTime.UtcNow;
        UpdatedByUserId = assignedByUserId;

        _assignments.Add(new CaseAssignment(Id, officerUserId, assignedByUserId, notes));
    }

    /// <summary>
    /// Initiates a completeness check on a submitted case.
    /// </summary>
    public void StartCompletenessCheck(Guid officerUserId)
    {
        EnsureStatus(CaseStatus.Submitted, "Completeness check can only begin on a Submitted case.");

        var fromStatus = Status;
        Status = CaseStatus.CompletenessCheck;
        UpdatedAtUtc = DateTime.UtcNow;
        UpdatedByUserId = officerUserId;

        _statusHistory.Add(new CaseStatusHistory(
            Id,
            fromStatus,
            CaseStatus.CompletenessCheck,
            officerUserId,
            "Intake completeness check initiated"));
    }

    /// <summary>
    /// Records the result of an intake completeness assessment.
    /// Complete moves the case to InReview; Incomplete returns the case for correction.
    /// </summary>
    public void RecordCompletenessReview(
        CompletenessOutcome outcome,
        string? notes,
        Guid officerUserId)
    {
        if (Status != CaseStatus.CompletenessCheck && Status != CaseStatus.Submitted)
            throw new InvalidOperationException($"Completeness review cannot be recorded when in '{Status}' status.");

        _completenessReviews.Add(new CompletenessReview(Id, officerUserId, outcome, notes));

        var fromStatus = Status;
        var toStatus = outcome == CompletenessOutcome.Complete
            ? CaseStatus.InReview
            : CaseStatus.ReturnedForCorrection;

        Status = toStatus;
        UpdatedAtUtc = DateTime.UtcNow;
        UpdatedByUserId = officerUserId;

        _statusHistory.Add(new CaseStatusHistory(
            Id,
            fromStatus,
            toStatus,
            officerUserId,
            outcome == CompletenessOutcome.Complete
                ? "Completeness check passed; proceeding to review"
                : "Completeness check failed; returned for correction"));
    }

    /// <summary>
    /// Requests corrections or missing items from the applicant.
    /// Transitions the case to ReturnedForCorrection.
    /// </summary>
    public void RequestCorrection(
        string instructions,
        IEnumerable<(string FieldOrDocument, string Description)> items,
        Guid officerUserId)
    {
        if (Status != CaseStatus.Submitted && Status != CaseStatus.CompletenessCheck && Status != CaseStatus.InReview)
            throw new InvalidOperationException($"Correction cannot be requested when in '{Status}' status.");

        var correctionRequest = new CorrectionRequest(Id, officerUserId, instructions);
        foreach (var (field, desc) in items)
        {
            correctionRequest.AddItem(field, desc);
        }

        _correctionRequests.Add(correctionRequest);

        var fromStatus = Status;
        Status = CaseStatus.ReturnedForCorrection;
        UpdatedAtUtc = DateTime.UtcNow;
        UpdatedByUserId = officerUserId;

        _statusHistory.Add(new CaseStatusHistory(
            Id,
            fromStatus,
            CaseStatus.ReturnedForCorrection,
            officerUserId,
            $"Deficiencies requested: {instructions}"));
    }

    /// <summary>
    /// Records substantive examination findings and recommendation.
    /// Transitions the case to AwaitingDecision.
    /// </summary>
    public void RecordReview(
        string findings,
        string? recommendation,
        Guid officerUserId)
    {
        EnsureStatus(CaseStatus.InReview, "Substantive review can only be recorded when in InReview status.");

        _reviews.Add(new ReviewRecord(Id, officerUserId, findings, recommendation));

        var fromStatus = Status;
        Status = CaseStatus.AwaitingDecision;
        UpdatedAtUtc = DateTime.UtcNow;
        UpdatedByUserId = officerUserId;

        _statusHistory.Add(new CaseStatusHistory(
            Id,
            fromStatus,
            CaseStatus.AwaitingDecision,
            officerUserId,
            $"Review completed with recommendation: {recommendation ?? "None"}"));
    }

    /// <summary>
    /// Records an authorized administrative decision (Approved or Rejected).
    /// If Approved, links the newly registered BusinessRecord ID.
    /// </summary>
    public void RecordDecision(
        DecisionOutcome outcome,
        string reasons,
        Guid decisionMakerUserId,
        Guid? businessRecordId = null)
    {
        EnsureStatus(CaseStatus.AwaitingDecision, "A decision can only be recorded when in AwaitingDecision status.");

        // Doc 05 FR-004 separation of duties: nobody decides on work they performed themselves
        if (_reviews.Any(r => r.ReviewerUserId == decisionMakerUserId))
            throw new InvalidOperationException(
                "Separation of duties: the officer who reviewed this application cannot also record its decision.");
        if (IntakeChannel == IntakeChannel.Counter && CreatedByUserId == decisionMakerUserId)
            throw new InvalidOperationException(
                "Separation of duties: the officer who captured this application cannot also record its decision.");

        if (outcome == DecisionOutcome.Approved)
        {
            if (businessRecordId is null || businessRecordId == Guid.Empty)
                throw new ArgumentException("Approved decision requires a valid BusinessRecord ID.", nameof(businessRecordId));

            BusinessRecordId = businessRecordId;
        }

        _decisions.Add(new DecisionRecord(Id, decisionMakerUserId, outcome, reasons));

        var fromStatus = Status;
        var toStatus = outcome == DecisionOutcome.Approved ? CaseStatus.Approved : CaseStatus.Rejected;

        Status = toStatus;
        UpdatedAtUtc = DateTime.UtcNow;
        UpdatedByUserId = decisionMakerUserId;

        _statusHistory.Add(new CaseStatusHistory(
            Id,
            fromStatus,
            toStatus,
            decisionMakerUserId,
            $"Decision recorded: {outcome}. {reasons}"));
    }

    /// <summary>
    /// Closes a finalized case.
    /// </summary>
    public void Close(Guid actorUserId, string reason)
    {
        if (Status != CaseStatus.Approved && Status != CaseStatus.Rejected)
            throw new InvalidOperationException($"Cannot close case from '{Status}' status. Terminal status required.");

        var fromStatus = Status;
        Status = CaseStatus.Closed;
        UpdatedAtUtc = DateTime.UtcNow;
        UpdatedByUserId = actorUserId;

        _statusHistory.Add(new CaseStatusHistory(
            Id,
            fromStatus,
            CaseStatus.Closed,
            actorUserId,
            reason));
    }

    private void EnsureStatus(CaseStatus expected, string message)
    {
        if (Status != expected)
            throw new InvalidOperationException(message);
    }
}
