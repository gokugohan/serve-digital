using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Infrastructure.Audit;
using ServeDigital.Infrastructure.Identity;
using ServeDigital.Infrastructure.Persistence;
using ServeDigital.Infrastructure.Persistence.Interceptors;

namespace ServeDigital.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // ── EF Core interceptors (must be registered before DbContext) ─────────
        services.AddSingleton<AuditableEntityInterceptor>();

        // ── EF Core / PostgreSQL ───────────────────────────────────────────────
        services.AddDbContext<ApplicationDbContext>((sp, options) =>
        {
            var interceptor = sp.GetRequiredService<AuditableEntityInterceptor>();
            options
                .UseNpgsql(
                    configuration.GetConnectionString("DefaultConnection"),
                    npgsql => npgsql.MigrationsAssembly(
                        typeof(ApplicationDbContext).Assembly.FullName))
                .AddInterceptors(interceptor);
        });

        // Register the concrete context as the interface used by Application handlers
        services.AddScoped<IApplicationDbContext>(
            sp => sp.GetRequiredService<ApplicationDbContext>());

        // ── ASP.NET Core Identity ──────────────────────────────────────────────
        // Cookie auth is configured in Program.cs via AddAuthentication / AddCookie.
        services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredLength = 8;

                options.User.RequireUniqueEmail = true;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.Lockout.MaxFailedAccessAttempts = 5;
            })
            .AddRoles<ApplicationRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();
            // SignInManager and token providers are ASP.NET Core concerns registered in Program.cs.

        // ── Application services ───────────────────────────────────────────────
        services.AddScoped<IAuditService, AuditService>();

        // ── CQRS handlers ──────────────────────────────────────────────────────
        // Registered here since they reference Infrastructure types indirectly.
        // A future MediatR integration would replace these explicit registrations.
        services.AddScoped<
            ServeDigital.Application.BusinessRecords.Commands.CreateBusinessRecord.CreateBusinessRecordHandler>();
        services.AddScoped<
            ServeDigital.Application.BusinessRecords.Queries.GetBusinessRecords.GetBusinessRecordsHandler>();

        return services;
    }
}
