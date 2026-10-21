namespace ServeDigital.Domain.CaseManagement;

/// <summary>
/// Status of an individual deficiency item within a correction request.
/// </summary>
public enum CorrectionItemStatus
{
    /// <summary>Awaiting resolution or document submission by the applicant.</summary>
    Pending = 1,

    /// <summary>Resolved or accepted by the reviewing officer.</summary>
    Resolved = 2
}
