using ServeDigital.Domain.Common;

namespace ServeDigital.Domain.CaseManagement;

/// <summary>
/// Immutable record of a case being assigned or reassigned to an officer.
/// Enforces Doc 06 Section 7.1.
/// </summary>
public sealed class CaseAssignment : Entity
{
    public Guid CaseId { get; private set; }
    public Guid AssignedToUserId { get; private set; }
    public Guid AssignedByUserId { get; private set; }
    public DateTime AssignedAtUtc { get; private set; }
    public string? Notes { get; private set; }

    private CaseAssignment() { } // EF Core

    public CaseAssignment(
        Guid caseId,
        Guid assignedToUserId,
        Guid assignedByUserId,
        string? notes = null)
    {
        Id = Guid.NewGuid();
        CaseId = caseId;
        AssignedToUserId = assignedToUserId;
        AssignedByUserId = assignedByUserId;
        AssignedAtUtc = DateTime.UtcNow;
        Notes = notes?.Trim();
    }
}
