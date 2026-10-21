using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Infrastructure.Audit;
using ServeDigital.Infrastructure.Identity;
using ServeDigital.Infrastructure.Persistence;
using ServeDigital.Infrastructure.Persistence.Interceptors;
using ServeDigital.Infrastructure.Services;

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

        // ── Application services ───────────────────────────────────────────────
        services.AddScoped<IAuditService, AuditService>();
        services.AddSingleton<ICaseReferenceGenerator, CaseReferenceGenerator>();

        // ── CQRS handlers ──────────────────────────────────────────────────────
        // Business Records
        services.AddScoped<
            ServeDigital.Application.BusinessRecords.Commands.CreateBusinessRecord.CreateBusinessRecordHandler>();
        services.AddScoped<
            ServeDigital.Application.BusinessRecords.Commands.UpdateBusinessRecord.UpdateBusinessRecordHandler>();
        services.AddScoped<
            ServeDigital.Application.BusinessRecords.Commands.ActivateBusinessRecord.ActivateBusinessRecordHandler>();
        services.AddScoped<
            ServeDigital.Application.BusinessRecords.Commands.SuspendBusinessRecord.SuspendBusinessRecordHandler>();
        services.AddScoped<
            ServeDigital.Application.BusinessRecords.Commands.RevokeBusinessRecord.RevokeBusinessRecordHandler>();
        services.AddScoped<
            ServeDigital.Application.BusinessRecords.Queries.GetBusinessRecords.GetBusinessRecordsHandler>();
        services.AddScoped<
            ServeDigital.Application.BusinessRecords.Queries.GetBusinessRecordById.GetBusinessRecordByIdHandler>();
        services.AddScoped<
            ServeDigital.Application.BusinessRecords.Queries.CheckDuplicateBusinessName.CheckDuplicateBusinessNameHandler>();

        // Case Management
        services.AddScoped<
            ServeDigital.Application.Cases.Commands.CreateCase.CreateCaseHandler>();
        services.AddScoped<
            ServeDigital.Application.Cases.Commands.SubmitCase.SubmitCaseHandler>();
        services.AddScoped<
            ServeDigital.Application.Cases.Commands.AssignCase.AssignCaseHandler>();
        services.AddScoped<
            ServeDigital.Application.Cases.Commands.ReviewCompleteness.ReviewCompletenessHandler>();
        services.AddScoped<
            ServeDigital.Application.Cases.Commands.RequestCorrection.RequestCorrectionHandler>();
        services.AddScoped<
            ServeDigital.Application.Cases.Commands.RecordReview.RecordReviewHandler>();
        services.AddScoped<
            ServeDigital.Application.Cases.Commands.RecordDecision.RecordDecisionHandler>();
        services.AddScoped<
            ServeDigital.Application.Cases.Queries.GetCases.GetCasesHandler>();
        services.AddScoped<
            ServeDigital.Application.Cases.Queries.GetCaseById.GetCaseByIdHandler>();

        return services;
    }
}
