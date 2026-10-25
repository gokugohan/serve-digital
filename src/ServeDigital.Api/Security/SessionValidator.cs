using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using ServeDigital.Infrastructure.Identity;

namespace ServeDigital.Api.Security;

/// <summary>
/// Server-side validation of the session cookie on every request (Doc 05 FR-005).
/// A cookie is rejected when its user no longer exists, has been deactivated, or when the
/// user's security stamp has changed — which happens on sign-out, password change, or role
/// change — so a copied or stale cookie cannot be replayed.
/// </summary>
public static class SessionValidator
{
    public static async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        var services = context.HttpContext.RequestServices;
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var identityOptions = services.GetRequiredService<IOptions<IdentityOptions>>().Value;

        var userId = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        var stampInCookie = context.Principal?.FindFirstValue(identityOptions.ClaimsIdentity.SecurityStampClaimType);

        var user = userId is null ? null : await userManager.FindByIdAsync(userId);
        var valid = user is not null &&
                    user.IsActive &&
                    (!userManager.SupportsUserSecurityStamp ||
                     string.Equals(stampInCookie, await userManager.GetSecurityStampAsync(user), StringComparison.Ordinal));

        if (!valid)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(context.Scheme.Name);
        }
    }
}
