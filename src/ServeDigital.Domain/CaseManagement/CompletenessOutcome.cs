namespace ServeDigital.Domain.CaseManagement;

/// <summary>
/// Result of an intake officer's completeness review.
/// </summary>
public enum CompletenessOutcome
{
    /// <summary>All mandatory forms and required items are present.</summary>
    Complete = 1,

    /// <summary>Required items or documents are missing or deficient.</summary>
    Incomplete = 2
}
