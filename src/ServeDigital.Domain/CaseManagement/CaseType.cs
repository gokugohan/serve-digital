namespace ServeDigital.Domain.CaseManagement;

/// <summary>
/// Types of administrative cases supported by the platform.
/// </summary>
public enum CaseType
{
    /// <summary>New initial business registration application.</summary>
    NewRegistration = 1,

    /// <summary>Modification or amendment to an existing registered business.</summary>
    Amendment = 2,

    /// <summary>Periodic renewal of a registered business.</summary>
    Renewal = 3,

    /// <summary>Adding economic activities to a registered business (SERVE form SERVE_F_1-14).</summary>
    ActivityAddition = 4,

    /// <summary>
    /// Changing who is on the register for a business, or what it does: adding or ending activities, and
    /// adding or removing owners and representatives.
    /// </summary>
    RegisterChange = 5
}
