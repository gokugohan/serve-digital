using System.Security.Claims;
using ServeDigital.Application.Authorization;

namespace ServeDigital.Api.Security;

public static class ClaimsPrincipalExtensions
{
    /// <summary>True when the user holds any SERVE staff role; everyone else is an applicant.</summary>
    public static bool IsStaff(this ClaimsPrincipal user) => Policies.StaffRoles.Any(user.IsInRole);
}
