using Serilog;
using ServeDigital.Infrastructure;
using ServeDigital.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

// ---------------------------------------------------------------------------
// Bootstrap Serilog early so startup errors are captured
// ---------------------------------------------------------------------------
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console(outputTemplate:
        "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
    .CreateBootstrapLogger();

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
    // Infrastructure services (EF Core + PostgreSQL)
    // ------------------------------------------------------------------
    builder.Services.AddInfrastructure(builder.Configuration);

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

    // ------------------------------------------------------------------
    // Middleware pipeline
    // ------------------------------------------------------------------
    app.UseSerilogRequestLogging();

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
        app.UseCors("Development");
    }

    // ------------------------------------------------------------------
    // Health check endpoints
    // ------------------------------------------------------------------
    app.MapHealthChecks("/health");
    app.MapHealthChecks("/health/ready", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
    {
        Predicate = check => check.Tags.Contains("ready")
    });

    // ------------------------------------------------------------------
    // API v1 health endpoint (JSON, detailed)
    // ------------------------------------------------------------------
    app.MapGet("/api/v1/health", async (ApplicationDbContext dbContext) =>
    {
        var dbHealthy = false;
        string? dbError = null;

        try
        {
            dbHealthy = await dbContext.Database.CanConnectAsync();
        }
        catch (Exception ex)
        {
            dbError = ex.Message;
        }

        return Results.Ok(new
        {
            status = dbHealthy ? "healthy" : "unhealthy",
            timestamp = DateTimeOffset.UtcNow,
            application = new
            {
                name = "SERVE Digital API",
                environment = app.Environment.EnvironmentName,
            },
            database = new
            {
                connected = dbHealthy,
                error = dbError,
            }
        });
    })
    .WithName("GetHealth")
    .WithTags("Health");

    app.Run();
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
