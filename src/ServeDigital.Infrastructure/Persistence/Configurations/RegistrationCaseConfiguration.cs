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
        builder.Property(c => c.ReceiptNumber).HasMaxLength(30);
        builder.Property(c => c.ShareCapital).HasPrecision(18, 2);
        builder.HasIndex(c => c.ReceiptNumber).IsUnique().HasFilter("\"ReceiptNumber\" IS NOT NULL");

        builder.Property(c => c.IntakeChannel)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(IntakeChannel.Online)
            .IsRequired();

        // Captured application details (Doc 05 §7 step 2)
        builder.OwnsOne(c => c.Applicant, a =>
        {
            a.Property(p => p.FullName).HasColumnName("ApplicantFullName").HasMaxLength(200);
            a.Property(p => p.IdentificationType).HasColumnName("ApplicantIdType").HasMaxLength(50);
            a.Property(p => p.IdentificationNumber).HasColumnName("ApplicantIdNumber").HasMaxLength(50);
            a.Property(p => p.PhoneNumber).HasColumnName("ApplicantPhone").HasMaxLength(50);
            a.Property(p => p.Email).HasColumnName("ApplicantEmail").HasMaxLength(256);
            a.Property(p => p.Capacity).HasColumnName("ApplicantCapacity").HasConversion<string>().HasMaxLength(50);
            a.Property(p => p.Nationality).HasColumnName("ApplicantNationality").HasMaxLength(100);
            a.Property(p => p.DateOfBirth).HasColumnName("ApplicantDateOfBirth");
            a.Property(p => p.ResidentialAddress).HasColumnName("ApplicantResidentialAddress").HasMaxLength(300);
            a.Property(p => p.PreferredLanguage).HasColumnName("ApplicantPreferredLanguage").HasConversion<string>().HasMaxLength(20);
        });
        builder.Navigation(c => c.Applicant).IsRequired(false);

        builder.OwnsOne(c => c.BusinessParticulars, b =>
        {
            b.Property(p => p.Origin).HasColumnName("BusinessOrigin").HasConversion<string>().HasMaxLength(20);
            b.Property(p => p.PhoneNumber).HasColumnName("BusinessPhone").HasMaxLength(50);
            b.Property(p => p.Email).HasColumnName("BusinessEmail").HasMaxLength(256);
            b.Property(p => p.ObjectClauseArticle).HasColumnName("BusinessObjectClauseArticle").HasMaxLength(20);
            b.Property(p => p.ExistingTaxIdentificationNumber).HasColumnName("BusinessExistingTin").HasMaxLength(50);
        });
        builder.Navigation(c => c.BusinessParticulars).IsRequired(false);

        builder.OwnsOne(c => c.Address, a =>
        {
            a.Property(p => p.Municipality).HasColumnName("AddressMunicipality").HasMaxLength(100);
            a.Property(p => p.AdministrativePost).HasColumnName("AddressAdministrativePost").HasMaxLength(100);
            a.Property(p => p.Suco).HasColumnName("AddressSuco").HasMaxLength(100);
            a.Property(p => p.StreetAddress).HasColumnName("AddressStreet").HasMaxLength(300);
        });
        builder.Navigation(c => c.Address).IsRequired(false);

        builder.OwnsMany(c => c.ProposedActivities, a =>
        {
            a.ToTable("CaseProposedActivities", "cases");
            a.WithOwner().HasForeignKey("CaseId");
            a.HasKey(p => p.Id);
            a.Property(p => p.Id).ValueGeneratedNever();
            a.Property(p => p.EconomicActivityId).IsRequired();
            a.Property(p => p.ActivityCode).HasMaxLength(20).IsRequired();
            a.Property(p => p.Description).HasMaxLength(500).IsRequired();
        });

        builder.OwnsMany(c => c.ProposedPeople, p =>
        {
            p.ToTable("CaseProposedPeople", "cases");
            p.WithOwner().HasForeignKey("CaseId");
            p.HasKey(x => x.Id);
            p.Property(x => x.Id).ValueGeneratedNever();
            p.Property(x => x.FullName).HasMaxLength(200).IsRequired();
            p.Property(x => x.IdentificationNumber).HasMaxLength(50).IsRequired();
            p.Property(x => x.Role).HasMaxLength(100).IsRequired();
            p.Property(x => x.Nationality).HasMaxLength(100);
            p.Property(x => x.CapitalContribution).HasPrecision(18, 2);
            p.Property(x => x.IdentificationType).HasMaxLength(50);
            p.Property(x => x.CivilStatus).HasConversion<string>().HasMaxLength(20);
            p.Property(x => x.PersonalTaxIdentificationNumber).HasMaxLength(50);
            p.Property(x => x.PhoneNumber).HasMaxLength(50);
        });

        builder.OwnsMany(c => c.ProposedRemovals, r =>
        {
            r.ToTable("CaseProposedRemovals", "cases");
            r.WithOwner().HasForeignKey("CaseId");
            r.HasKey(x => x.Id);
            r.Property(x => x.Id).ValueGeneratedNever();
            r.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20).IsRequired();
            r.Property(x => x.TargetId).IsRequired();
            r.Property(x => x.Description).HasMaxLength(600).IsRequired();
        });

        builder.OwnsMany(c => c.ProposedContributions, r =>
        {
            r.ToTable("CaseProposedContributions", "cases");
            r.WithOwner().HasForeignKey("CaseId");
            r.HasKey(x => x.Id);
            r.Property(x => x.Id).ValueGeneratedNever();
            r.Property(x => x.RepresentativeId).IsRequired();
            r.Property(x => x.FullName).HasMaxLength(200).IsRequired();
            r.Property(x => x.Amount).HasPrecision(18, 2);
        });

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
