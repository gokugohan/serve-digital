namespace ServeDigital.Domain.CaseManagement;

/// <summary>
/// Lifecycle statuses for a registration case.
/// Enforces TO-BE Process 01 and Section 13 lifecycle definitions.
/// </summary>
public enum CaseStatus
{
    /// <summary>Application is being prepared by the applicant or officer.</summary>
    Draft = 1,

    /// <summary>Application has been formally submitted and awaits intake/completeness review.</summary>
    Submitted = 2,

    /// <summary>Intake or completeness check is underway.</summary>
    CompletenessCheck = 3,

    /// <summary>Case has missing or deficient items returned to the applicant for correction.</summary>
    ReturnedForCorrection = 4,

    /// <summary>Substantive review and assessment is in progress by an officer.</summary>
    InReview = 5,

    /// <summary>Substantive review is complete and the case awaits an authorized decision.</summary>
    AwaitingDecision = 6,

    /// <summary>An authorized positive decision has been recorded and a business record registered.</summary>
    Approved = 7,

    /// <summary>An authorized rejection decision has been recorded with formal reasons.</summary>
    Rejected = 8,

    /// <summary>Case processing is terminated or archived.</summary>
    Closed = 9
}
