using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using Serilog;
using ServeDigital.Api.Middleware;
using ServeDigital.Api.Security;
using ServeDigital.Application.Authorization;
using ServeDigital.Infrastructure;
using ServeDigital.Infrastructure.Identity;
using ServeDigital.Infrastructure.Jobs;
using ServeDigital.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Hangfire;
using Hangfire.PostgreSql;

// ---------------------------------------------------------------------------
// Bootstrap Serilog early so startup errors are captured
// ---------------------------------------------------------------------------
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console(outputTemplate:
        "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
    .CreateLogger();

try
{
    Log.Information("Starting SERVE Digital API");

    var builder = WebApplication.CreateBuilder(args);

    // ------------------------------------------------------------------
    // Serilog — structured logging (replaces default providers)
    // ------------------------------------------------------------------
    builder.Host.UseSerilog((context, services, configuration) => configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .WriteTo.Console(outputTemplate:
            "[{Timestamp:HH:mm:ss} {Level:u3}] {SourceContext}{NewLine}  {Message:lj}{NewLine}{Exception}"));

    // ------------------------------------------------------------------
    // Infrastructure services (EF Core, Identity, Audit)
    // ------------------------------------------------------------------
    builder.Services.AddInfrastructure(builder.Configuration);

    // ------------------------------------------------------------------
    // Hangfire background jobs (PostgreSQL storage)
    // ------------------------------------------------------------------
    builder.Services.AddHangfire(config => config
        .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
        .UseSimpleAssemblyNameTypeSerializer()
        .UseRecommendedSerializerSettings()
        .UsePostgreSqlStorage(c =>
            c.UseNpgsqlConnection(builder.Configuration.GetConnectionString("DefaultConnection"))));
    builder.Services.AddHangfireServer(options =>
    {
        options.WorkerCount = 2;
    });

    // SignInManager requires IHttpContextAccessor (ASP.NET Core concern, registered here)
    builder.Services.AddHttpContextAccessor();
    builder.Services.AddScoped<SignInManager<ApplicationUser>>();

    // ------------------------------------------------------------------
    // Authentication — cookie-based (Doc 06 §9.1: same-origin default)
    // ------------------------------------------------------------------
    builder.Services
        .AddAuthentication(IdentityConstants.ApplicationScheme)
        .AddCookie(IdentityConstants.ApplicationScheme, options =>
        {
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
                ? CookieSecurePolicy.None      // HTTP acceptable in dev
                : CookieSecurePolicy.Always;   // HTTPS required in production
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.Name = "serve.session";
            options.ExpireTimeSpan = TimeSpan.FromHours(8);
            options.SlidingExpiration = true;

            // Revocable sessions: reject cookies of deactivated users or with a stale security stamp
            options.Events.OnValidatePrincipal = SessionValidator.ValidateAsync;

            // Return 401/403 JSON instead of redirect for API clients
            options.Events.OnRedirectToLogin = ctx =>
            {
                ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            };
            options.Events.OnRedirectToAccessDenied = ctx =>
            {
                ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
        });

    // ------------------------------------------------------------------
    // Authorization — policy-based (Doc 06 §9.2)
    // ------------------------------------------------------------------
    builder.Services.AddAuthorizationBuilder()
        .AddPolicy(Policies.CanViewBusinessRecords, policy =>
            policy.RequireRole("Administrator", "RegistrationOfficer", "Supervisor"))
        .AddPolicy(Policies.CanManageBusinessRecords, policy =>
            policy.RequireRole("Administrator", "RegistrationOfficer"))
        .AddPolicy(Policies.CanRecordDecisions, policy =>
            policy.RequireRole("Administrator", "RegistrationOfficer"))
        .AddPolicy(Policies.CanManageUsers, policy =>
            policy.RequireRole("Administrator"))
        .AddPolicy(Policies.CanViewReports, policy =>
            policy.RequireRole("Administrator", "Supervisor"))
        .AddPolicy(Policies.CanManageCases, policy =>
            policy.RequireRole("Administrator", "RegistrationOfficer", "Supervisor"))
        .AddPolicy(Policies.CanAssignCases, policy =>
            policy.RequireRole("Administrator", "Supervisor"))
        .AddPolicy(Policies.CanManageActivities, policy =>
            policy.RequireRole("Administrator"))
        .AddPolicy(Policies.CanManageConfiguration, policy =>
            policy.RequireRole("Administrator"));

    // ------------------------------------------------------------------
    // MVC controllers
    // ------------------------------------------------------------------
    builder.Services.AddControllers()
        .AddJsonOptions(options =>
        {
            // Serialize all enums as strings (e.g. "Approved" not 0)
            options.JsonSerializerOptions.Converters.Add(
                new System.Text.Json.Serialization.JsonStringEnumConverter());
        });

    // ------------------------------------------------------------------
    // Health checks
    // ------------------------------------------------------------------
    builder.Services.AddHealthChecks()
        .AddNpgSql(
            builder.Configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Connection string 'DefaultConnection' is not configured."),
            name: "postgresql",
            tags: ["db", "ready"]);

    // ------------------------------------------------------------------
    // OpenAPI / Swagger
    // ------------------------------------------------------------------
    builder.Services.AddOpenApi();

    // ------------------------------------------------------------------
    // ProblemDetails (RFC 7807 structured error responses)
    // ------------------------------------------------------------------
    builder.Services.AddProblemDetails();

    // ------------------------------------------------------------------
    // Rate Limiting (Doc 06 §9: protect against brute force and abuse)
    // Partitioned by client IP, with higher threshold for dev/test suites.
    // ------------------------------------------------------------------
    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.AddPolicy("auth-policy", httpContext =>
            RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: httpContext.Connection.RemoteIpAddress?.ToString()
                              ?? httpContext.Request.Headers["X-Forwarded-For"].FirstOrDefault()
                              ?? "local-client",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = builder.Environment.IsDevelopment() ? 1000 : 30,
                    Window = TimeSpan.FromMinutes(1),
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    QueueLimit = 0,
                }));

        // Anonymous register lookups (name check, NUE verification): a person checks a handful of
        // businesses, so a per-minute burst limit plus an hourly cap keeps them usable while making
        // a bulk copy of the register slow (a full scrape from one address takes days, not hours).
        // Separate from auth-policy so lookups never use up a visitor's login attempts.
        // Behind CapRover the client address comes from X-Forwarded-For (ASPNETCORE_FORWARDEDHEADERS_ENABLED).
        var isDev = builder.Environment.IsDevelopment();
        options.AddPolicy("public-lookup", new PublicLookupRateLimitPolicy(
            perMinute: isDev ? 1000 : 20,
            perHour: isDev ? 100_000 : 300));
    });

    // ------------------------------------------------------------------
    // CORS — development only (allow Next.js dev server)
    // ------------------------------------------------------------------
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("Development", policy =>
        {
            policy.WithOrigins("http://localhost:3000")
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials();
        });
    });

    var app = builder.Build();

    await StartupInitializer.InitializeAsync(
        app.Services, app.Configuration, app.Services.GetRequiredService<ILogger<Program>>());

    app.Services.GetRequiredService<IRecurringJobManager>().AddOrUpdate<OverdueApplicationsJob>(
        OverdueApplicationsJob.JobId,
        job => job.RunAsync(CancellationToken.None),
        Cron.Hourly());

    // ------------------------------------------------------------------
    // Middleware pipeline
    // ------------------------------------------------------------------
    app.UseExceptionHandler();
    app.UseSerilogRequestLogging();
    app.UseSecurityHeaders();

    if (!app.Environment.IsDevelopment())
    {
        app.UseHsts();
        app.UseHttpsRedirection();
    }

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
        app.UseCors("Development");
    }

    app.UseRateLimiter();
    app.UseAuthentication();
    app.UseAuthorization();

    // ------------------------------------------------------------------
    // Hangfire dashboard (Admin only)
    // ------------------------------------------------------------------
    app.UseHangfireDashboard("/admin/jobs", new DashboardOptions
    {
        Authorization = new[] { new HangfireAdminAuthorizationFilter(app.Environment) }
    });

    // ------------------------------------------------------------------
    // Health check endpoints (unauthenticated — operational monitoring)
    // ------------------------------------------------------------------
    app.MapHealthChecks("/health");
    app.MapHealthChecks("/health/ready", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
    {
        Predicate = check => check.Tags.Contains("ready")
    });

    // ------------------------------------------------------------------
    // API v1 health endpoint (JSON, detailed)
    // ------------------------------------------------------------------
    // Anonymous: reports status only. Exception details and environment stay in the server log.
    app.MapGet("/api/v1/health", async (ApplicationDbContext dbContext, ILogger<Program> logger) =>
    {
        var dbHealthy = false;
        try
        {
            dbHealthy = await dbContext.Database.CanConnectAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Health check: database connection failed");
        }

        return Results.Ok(new
        {
            status = dbHealthy ? "healthy" : "unhealthy",
            timestamp = DateTimeOffset.UtcNow,
            application = new { name = "SERVE Digital API" },
            database = new { connected = dbHealthy },
        });
    })
    .WithName("GetHealth")
    .WithTags("Health")
    .AllowAnonymous();

    // ------------------------------------------------------------------
    // MVC controller routes
    // ------------------------------------------------------------------
    app.MapControllers();

    app.Run();
}
catch (HostAbortedException)
{
    // Thrown by EF Core design-time tooling (dotnet ef ...) after it has
    // extracted the services it needs from builder.Build() — not a real failure.
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}

// ---------------------------------------------------------------------------
// Make the Program class accessible for integration tests
// ---------------------------------------------------------------------------
public partial class Program { }
