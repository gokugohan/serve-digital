using ServeDigital.Domain.Common;

namespace ServeDigital.Domain.CaseManagement;

/// <summary>
/// Record of an authorized administrative decision on a case (Approved or Rejected).
/// Enforces Doc 05 FR-021 and Doc 06 Section 7.5.
/// Cannot be silently overwritten.
/// </summary>
public sealed class DecisionRecord : Entity
{
    public Guid CaseId { get; private set; }
    public Guid DecisionMakerUserId { get; private set; }
    public DateTime DecidedAtUtc { get; private set; }
    public DecisionOutcome Outcome { get; private set; }
    public string Reasons { get; private set; } = string.Empty;

    private DecisionRecord() { } // EF Core

    public DecisionRecord(
        Guid caseId,
        Guid decisionMakerUserId,
        DecisionOutcome outcome,
        string reasons)
    {
        if (string.IsNullOrWhiteSpace(reasons))
            throw new ArgumentException("Decision reasons must not be empty.", nameof(reasons));

        Id = Guid.NewGuid();
        CaseId = caseId;
        DecisionMakerUserId = decisionMakerUserId;
        DecidedAtUtc = DateTime.UtcNow;
        Outcome = outcome;
        Reasons = reasons.Trim();
    }
}
