using Microsoft.AspNetCore.Identity;

namespace ServeDigital.Infrastructure.Identity;

/// <summary>
/// The application's user entity, extending ASP.NET Core Identity's <see cref="IdentityUser{TKey}"/>
/// with a strongly-typed Guid key and application-specific fields.
/// </summary>
public class ApplicationUser : IdentityUser<Guid>
{
    /// <summary>
    /// The user's full display name as shown in the UI and audit records.
    /// Must not include passwords or other credentials.
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>
    /// Whether this account is permitted to authenticate.
    /// Disabled accounts are rejected at login regardless of password validity.
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>UTC timestamp when the user account was created.</summary>
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
