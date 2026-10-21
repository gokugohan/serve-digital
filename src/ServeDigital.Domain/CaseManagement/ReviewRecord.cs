using ServeDigital.Domain.Common;

namespace ServeDigital.Domain.CaseManagement;

/// <summary>
/// Record of a substantive examination, review findings, and recommendations.
/// Enforces Doc 05 FR-020 and Doc 06 Section 7.1.
/// </summary>
public sealed class ReviewRecord : Entity
{
    public Guid CaseId { get; private set; }
    public Guid ReviewerUserId { get; private set; }
    public DateTime ReviewedAtUtc { get; private set; }
    public string Findings { get; private set; } = string.Empty;
    public string? Recommendation { get; private set; }

    private ReviewRecord() { } // EF Core

    public ReviewRecord(
        Guid caseId,
        Guid reviewerUserId,
        string findings,
        string? recommendation = null)
    {
        if (string.IsNullOrWhiteSpace(findings))
            throw new ArgumentException("Review findings must not be empty.", nameof(findings));

        Id = Guid.NewGuid();
        CaseId = caseId;
        ReviewerUserId = reviewerUserId;
        ReviewedAtUtc = DateTime.UtcNow;
        Findings = findings.Trim();
        Recommendation = recommendation?.Trim();
    }
}
