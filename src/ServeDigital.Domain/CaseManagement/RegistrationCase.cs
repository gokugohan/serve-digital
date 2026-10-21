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
    /// Submits the case for formal intake and review.
    /// Permitted from Draft or ReturnedForCorrection.
    /// </summary>
    public void Submit(Guid actorUserId)
    {
        if (Status != CaseStatus.Draft && Status != CaseStatus.ReturnedForCorrection)
            throw new InvalidOperationException($"Cannot submit a case in '{Status}' status.");

        if (string.IsNullOrWhiteSpace(LegalName))
            throw new InvalidOperationException("Cannot submit a case without a valid legal name.");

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
