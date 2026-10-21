using Hangfire.Annotations;
using Hangfire.Dashboard;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ServeDigital.Infrastructure.Jobs;

/// <summary>
/// Authorizes access to the Hangfire dashboard.
/// In Development mode, permits access so administrators and evaluators can inspect background jobs.
/// In Production, enforces that the user must be authenticated in the Administrator role.
/// </summary>
public sealed class HangfireAdminAuthorizationFilter : IDashboardAuthorizationFilter
{
    private readonly IHostEnvironment? _environment;

    public HangfireAdminAuthorizationFilter(IHostEnvironment? environment = null)
    {
        _environment = environment;
    }

    public bool Authorize([NotNull] DashboardContext context)
    {
        var httpContext = context.GetHttpContext();
        if (httpContext is null) return false;

        var env = _environment ?? httpContext.RequestServices.GetService<IHostEnvironment>();
        if (env?.IsDevelopment() == true)
        {
            return true;
        }

        return httpContext.User.Identity?.IsAuthenticated == true &&
               httpContext.User.IsInRole("Administrator");
    }
}
