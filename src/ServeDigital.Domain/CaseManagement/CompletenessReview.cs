using ServeDigital.Domain.Common;

namespace ServeDigital.Domain.CaseManagement;

/// <summary>
/// Record of an intake completeness assessment.
/// Enforces Doc 05 FR-016 and Doc 06 Section 7.1.
/// </summary>
public sealed class CompletenessReview : Entity
{
    public Guid CaseId { get; private set; }
    public Guid ReviewerUserId { get; private set; }
    public DateTime ReviewedAtUtc { get; private set; }
    public CompletenessOutcome Outcome { get; private set; }
    public string? Notes { get; private set; }

    private CompletenessReview() { } // EF Core

    public CompletenessReview(
        Guid caseId,
        Guid reviewerUserId,
        CompletenessOutcome outcome,
        string? notes = null)
    {
        Id = Guid.NewGuid();
        CaseId = caseId;
        ReviewerUserId = reviewerUserId;
        ReviewedAtUtc = DateTime.UtcNow;
        Outcome = outcome;
        Notes = notes?.Trim();
    }
}
