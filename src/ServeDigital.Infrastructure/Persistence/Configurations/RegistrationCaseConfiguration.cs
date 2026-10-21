using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServeDigital.Domain.CaseManagement;

namespace ServeDigital.Infrastructure.Persistence.Configurations;

public class RegistrationCaseConfiguration : IEntityTypeConfiguration<RegistrationCase>
{
    public void Configure(EntityTypeBuilder<RegistrationCase> builder)
    {
        builder.ToTable("RegistrationCases", "cases");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.CaseReference)
            .HasMaxLength(50)
            .IsRequired();

        builder.HasIndex(c => c.CaseReference)
            .IsUnique();

        builder.Property(c => c.LegalName)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(c => c.CaseType)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(c => c.Status)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(c => c.BusinessType)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(c => c.ApplicantId).IsRequired();
        builder.Property(c => c.AssignedToUserId).IsRequired(false);
        builder.Property(c => c.BusinessRecordId).IsRequired(false);
        builder.Property(c => c.SubmittedAtUtc).IsRequired(false);
        builder.Property(c => c.ChangeReason).HasMaxLength(2000).IsRequired(false);

        builder.Property(c => c.CreatedAtUtc).IsRequired();
        builder.Property(c => c.UpdatedAtUtc).IsRequired();
        builder.Property(c => c.CreatedByUserId).IsRequired(false);
        builder.Property(c => c.UpdatedByUserId).IsRequired(false);

        builder.HasIndex(c => c.Status);
        builder.HasIndex(c => c.ApplicantId);
        builder.HasIndex(c => c.AssignedToUserId);
        builder.HasIndex(c => c.CreatedAtUtc);

        builder.HasMany(c => c.StatusHistory)
            .WithOne()
            .HasForeignKey(s => s.CaseId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(c => c.Assignments)
            .WithOne()
            .HasForeignKey(a => a.CaseId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(c => c.CompletenessReviews)
            .WithOne()
            .HasForeignKey(r => r.CaseId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(c => c.CorrectionRequests)
            .WithOne()
            .HasForeignKey(r => r.CaseId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(c => c.Reviews)
            .WithOne()
            .HasForeignKey(r => r.CaseId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(c => c.Decisions)
            .WithOne()
            .HasForeignKey(d => d.CaseId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
