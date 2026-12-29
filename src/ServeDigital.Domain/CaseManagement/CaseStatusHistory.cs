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

    private const int MaxReasonLength = 1000;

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
        // A summary: long instructions and decision reasons are kept in full on their own records
        Reason = reason?.Trim() is { Length: > MaxReasonLength } text ? $"{text[..(MaxReasonLength - 1)]}…" : reason?.Trim();
    }
}
