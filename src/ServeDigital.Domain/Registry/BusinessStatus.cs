namespace ServeDigital.Domain.Registry;

/// <summary>
/// The controlled lifecycle status of a <see cref="BusinessRecord"/>.
/// Status transitions must go through explicit domain operations; direct property assignment is not permitted.
/// </summary>
public enum BusinessStatus
{
    /// <summary>Record created but not yet submitted for processing.</summary>
    Draft = 0,

    /// <summary>Submitted and under active processing.</summary>
    UnderReview = 1,

    /// <summary>Registered and in good standing.</summary>
    Active = 2,

    /// <summary>Temporarily suspended pending corrective action or investigation.</summary>
    Suspended = 3,

    /// <summary>Registration cancelled; the business is no longer registered.</summary>
    Cancelled = 4,

    /// <summary>Registration revoked by authorities.</summary>
    Revoked = 5,

    /// <summary>Archived record.</summary>
    Archived = 6,
}
