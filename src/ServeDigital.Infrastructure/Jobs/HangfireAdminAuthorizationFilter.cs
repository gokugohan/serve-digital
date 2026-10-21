using Hangfire.Annotations;
using Hangfire.Dashboard;

namespace ServeDigital.Infrastructure.Jobs;

/// <summary>
/// Authorizes access to the Hangfire dashboard only for authenticated Administrators.
/// Protects operational background job inspection per security constraints.
/// </summary>
public sealed class HangfireAdminAuthorizationFilter : IDashboardAuthorizationFilter
{
    public bool Authorize([NotNull] DashboardContext context)
    {
        var httpContext = context.GetHttpContext();
        return httpContext.User.Identity?.IsAuthenticated == true &&
               httpContext.User.IsInRole("Administrator");
    }
}
