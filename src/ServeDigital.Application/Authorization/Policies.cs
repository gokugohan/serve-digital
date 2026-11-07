namespace ServeDigital.Application.Authorization;

/// <summary>
/// Named policy constants used by controllers and registered in <c>Program.cs</c>.
///
/// <para>
/// Policy names must match exactly between registration (AddAuthorization) and
/// usage ([Authorize(Policy = ...)]).
/// </para>
/// </summary>
public static class Policies
{
    /// <summary>User can view and search business records.</summary>
    public const string CanViewBusinessRecords = "CanViewBusinessRecords";

    /// <summary>User can create and update business records directly.</summary>
    public const string CanManageBusinessRecords = "CanManageBusinessRecords";

    /// <summary>User can record decisions on registration cases.</summary>
    public const string CanRecordDecisions = "CanRecordDecisions";

    /// <summary>User can manage other user accounts and roles.</summary>
    public const string CanManageUsers = "CanManageUsers";

    /// <summary>User can view operational reports and exports.</summary>
    public const string CanViewReports = "CanViewReports";

    /// <summary>Officer or Supervisor can process, review, and manage cases.</summary>
    public const string CanManageCases = "CanManageCases";

    /// <summary>Supervisor can assign and reassign cases to officers.</summary>
    public const string CanAssignCases = "CanAssignCases";

    /// <summary>Administrator can create, edit and retire entries in the economic activity catalog.</summary>
    public const string CanManageActivities = "CanManageActivities";

    /// <summary>Administrator can change system configuration, such as loading the existing register.</summary>
    public const string CanManageConfiguration = "CanManageConfiguration";

    /// <summary>Roles that work inside SERVE. Anyone else is treated as an applicant.</summary>
    public static readonly string[] StaffRoles = ["Administrator", "RegistrationOfficer", "Supervisor"];
}
