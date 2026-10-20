using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.Governance;
using ServeDigital.Domain.Registry;
using ServeDigital.Infrastructure.Identity;

namespace ServeDigital.Infrastructure.Persistence;

/// <summary>
/// The application's primary EF Core DbContext.
/// Derives from <see cref="IdentityDbContext{TUser, TRole, TKey}"/> to include
/// ASP.NET Core Identity tables alongside the application's own domain entities.
/// Implements <see cref="IApplicationDbContext"/> for Application-layer consumption.
/// </summary>
public class ApplicationDbContext
    : IdentityDbContext<ApplicationUser, ApplicationRole, Guid,
        IdentityUserClaim<Guid>, IdentityUserRole<Guid>, IdentityUserLogin<Guid>,
        IdentityRoleClaim<Guid>, IdentityUserToken<Guid>>,
      IApplicationDbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    // ── Domain DbSets ─────────────────────────────────────────────────────────

    public DbSet<BusinessRecord> BusinessRecords => Set<BusinessRecord>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();

    // ── Model configuration ───────────────────────────────────────────────────

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder); // Must be called first for Identity tables

        // Apply all IEntityTypeConfiguration<T> classes in this assembly
        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        // Move Identity tables to the "identity" schema
        builder.Entity<ApplicationUser>().ToTable("Users", "identity");
        builder.Entity<ApplicationRole>().ToTable("Roles", "identity");
        builder.Entity<IdentityUserRole<Guid>>().ToTable("UserRoles", "identity");
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("UserClaims", "identity");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("UserLogins", "identity");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("UserTokens", "identity");
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("RoleClaims", "identity");

        // Seed roles — IDs are fixed GUIDs so re-running migrations is idempotent
        SeedRoles(builder);
    }

    private static void SeedRoles(ModelBuilder builder)
    {
        builder.Entity<ApplicationRole>().HasData(
            new ApplicationRole("Administrator")
            {
                Id = new Guid("00000001-0000-0000-0000-000000000001"),
                NormalizedName = "ADMINISTRATOR",
                Description = "Full system access including user management and configuration.",
                ConcurrencyStamp = "seed-admin",
            },
            new ApplicationRole("RegistrationOfficer")
            {
                Id = new Guid("00000001-0000-0000-0000-000000000002"),
                NormalizedName = "REGISTRATIONOFFICER",
                Description = "Processes registration cases, records completeness reviews and decisions.",
                ConcurrencyStamp = "seed-officer",
            },
            new ApplicationRole("Supervisor")
            {
                Id = new Guid("00000001-0000-0000-0000-000000000003"),
                NormalizedName = "SUPERVISOR",
                Description = "Oversight of case processing, access to operational reports.",
                ConcurrencyStamp = "seed-supervisor",
            },
            new ApplicationRole("Applicant")
            {
                Id = new Guid("00000001-0000-0000-0000-000000000004"),
                NormalizedName = "APPLICANT",
                Description = "Permitted to submit and track own registration cases. (Future self-service.)",
                ConcurrencyStamp = "seed-applicant",
            }
        );
    }
}
