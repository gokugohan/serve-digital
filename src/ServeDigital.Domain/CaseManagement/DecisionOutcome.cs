namespace ServeDigital.Domain.CaseManagement;

/// <summary>
/// Possible outcomes for an authorized decision on a registration case.
/// </summary>
public enum DecisionOutcome
{
    /// <summary>Application is approved. Causes atomic creation of a BusinessRecord.</summary>
    Approved = 1,

    /// <summary>Application is formally rejected with legal/procedural justification.</summary>
    Rejected = 2
}
