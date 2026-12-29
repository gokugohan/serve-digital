using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.CaseManagement;
using ServeDigital.Domain.Documents;
using ServeDigital.Domain.Governance;
using ServeDigital.Domain.Notifications;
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
    public DbSet<BusinessRecordHistory> BusinessRecordHistories => Set<BusinessRecordHistory>();
    public DbSet<BusinessActivity> BusinessActivities => Set<BusinessActivity>();
    public DbSet<EconomicActivity> EconomicActivities => Set<EconomicActivity>();
    public DbSet<ClassificationHeading> ClassificationHeadings => Set<ClassificationHeading>();
    public DbSet<NameReservation> NameReservations => Set<NameReservation>();
    public DbSet<BusinessRepresentative> BusinessRepresentatives => Set<BusinessRepresentative>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();
    public DbSet<RegistrationCase> RegistrationCases => Set<RegistrationCase>();
    public DbSet<CaseStatusHistory> CaseStatusHistories => Set<CaseStatusHistory>();
    public DbSet<CaseAssignment> CaseAssignments => Set<CaseAssignment>();
    public DbSet<CompletenessReview> CompletenessReviews => Set<CompletenessReview>();
    public DbSet<CorrectionRequest> CorrectionRequests => Set<CorrectionRequest>();
    public DbSet<CorrectionItem> CorrectionItems => Set<CorrectionItem>();
    public DbSet<ReviewRecord> ReviewRecords => Set<ReviewRecord>();
    public DbSet<DecisionRecord> DecisionRecords => Set<DecisionRecord>();
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<DocumentVersion> DocumentVersions => Set<DocumentVersion>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<ProcessSettings> ProcessSettings => Set<ProcessSettings>();

    // ── SaveChanges state normalization ───────────────────────────────────────

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        NormalizeNewEntityStates();
        return base.SaveChangesAsync(cancellationToken);
    }

    public override int SaveChanges()
    {
        NormalizeNewEntityStates();
        return base.SaveChanges();
    }

    private void NormalizeNewEntityStates()
    {
        // When child entities with client-generated GUID primary keys are added to
        // navigation collections on an already-tracked aggregate root, EF Core's
        // ChangeTracker detects them with IsKeySet == true and defaults their state
        // to Modified. Because these entities are immutable append-only records that
        // do not yet exist in the database, their state must be normalized to Added
        // so that EF Core issues an INSERT rather than an UPDATE.
        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.State == EntityState.Modified &&
                (entry.Entity is CaseStatusHistory ||
                 entry.Entity is CaseAssignment ||
                 entry.Entity is CompletenessReview ||
                 entry.Entity is CorrectionRequest ||
                 entry.Entity is CorrectionItem ||
                 entry.Entity is ReviewRecord ||
                 entry.Entity is DecisionRecord ||
                 entry.Entity is BusinessRecordHistory ||
                 entry.Entity is DocumentVersion))
            {
                entry.State = EntityState.Added;
            }
        }
    }

    // ── Model configuration ───────────────────────────────────────────────────

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder); // Must be called first for Identity tables

        // Apply all IEntityTypeConfiguration<T> classes in this assembly
        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        builder.HasSequence<long>(Services.BusinessNumberGenerator.SequenceName, Services.BusinessNumberGenerator.SequenceSchema);
        builder.HasSequence<long>(Services.BusinessNumberGenerator.CafSequenceName, Services.BusinessNumberGenerator.SequenceSchema);
        builder.HasSequence<long>(Services.BusinessNumberGenerator.ReceiptSequenceName, Services.BusinessNumberGenerator.SequenceSchema);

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
