using Microsoft.AspNetCore.Identity;

namespace ServeDigital.Infrastructure.Identity;

/// <summary>
/// The application's role entity, extending ASP.NET Core Identity's <see cref="IdentityRole{TKey}"/>
/// with a strongly-typed Guid key.
///
/// <para>
/// Seeded roles: Administrator, RegistrationOfficer, Supervisor, Applicant.
/// See <see cref="ApplicationDbContext"/> data seeding.
/// </para>
/// </summary>
public class ApplicationRole : IdentityRole<Guid>
{
    public ApplicationRole() : base() { }
    public ApplicationRole(string roleName) : base(roleName) { }

    /// <summary>Human-readable description of the role's purpose and permissions.</summary>
    public string Description { get; set; } = string.Empty;
}
