using ServeDigital.Domain.Common;

namespace ServeDigital.Domain.CaseManagement;

/// <summary>
/// Immutable audit history record for every case state transition.
/// Enforces Doc 06 Section 7.4.
/// </summary>
public sealed class CaseStatusHistory : Entity
{
    public Guid CaseId { get; private set; }
    public CaseStatus FromStatus { get; private set; }
    public CaseStatus ToStatus { get; private set; }
    public Guid ChangedByUserId { get; private set; }
    public DateTime ChangedAtUtc { get; private set; }
    public string? Reason { get; private set; }

    private CaseStatusHistory() { } // EF Core

    public CaseStatusHistory(
        Guid caseId,
        CaseStatus fromStatus,
        CaseStatus toStatus,
        Guid changedByUserId,
        string? reason = null)
    {
        Id = Guid.NewGuid();
        CaseId = caseId;
        FromStatus = fromStatus;
        ToStatus = toStatus;
        ChangedByUserId = changedByUserId;
        ChangedAtUtc = DateTime.UtcNow;
        Reason = reason?.Trim();
    }
}
