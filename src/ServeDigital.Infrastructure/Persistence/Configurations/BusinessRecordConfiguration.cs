using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Infrastructure.Persistence.Configurations;

public class BusinessRecordConfiguration : IEntityTypeConfiguration<BusinessRecord>
{
    public void Configure(EntityTypeBuilder<BusinessRecord> builder)
    {
        builder.ToTable("BusinessRecords", "registry");

        builder.HasKey(b => b.Id);

        // NOTE: Optimistic concurrency via xmin will be added once the correct
        // Npgsql 10 extension method is confirmed. For M2 the Entity base carries
        // a Version uint property that can be wired up in a subsequent migration.

        builder.Property(b => b.CommencementDeclaredBy).HasMaxLength(200);
        builder.Property(b => b.ShareCapital).HasPrecision(18, 2);
        builder.Property(b => b.Origin).HasConversion<string>().HasMaxLength(20);
        builder.Property(b => b.ContactPhone).HasMaxLength(50);
        builder.Property(b => b.ContactEmail).HasMaxLength(256);
        builder.Property(b => b.TaxIdentificationNumber).HasMaxLength(30);
        builder.HasIndex(b => b.TaxIdentificationNumber)
            .IsUnique()
            .HasFilter("\"TaxIdentificationNumber\" IS NOT NULL");

        builder.Property(b => b.BusinessNumber)
            .HasMaxLength(50)
            .IsRequired(false);

        builder.HasIndex(b => b.BusinessNumber)
            .IsUnique()
            .HasFilter("\"BusinessNumber\" IS NOT NULL"); // partial unique index

        builder.Property(b => b.LegalName)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(b => b.BusinessType)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(b => b.Status)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(b => b.CreatedAtUtc).IsRequired();
        builder.Property(b => b.UpdatedAtUtc).IsRequired();
        builder.Property(b => b.CreatedByUserId).IsRequired(false);
        builder.Property(b => b.UpdatedByUserId).IsRequired(false);
        builder.Property(b => b.ExpirationDateUtc).IsRequired(false);
        builder.Property(b => b.LastRenewedAtUtc).IsRequired(false);

        builder.OwnsOne(b => b.RegisteredAddress, a =>
        {
            a.Property(p => p.Municipality).HasColumnName("AddressMunicipality").HasMaxLength(100);
            a.Property(p => p.AdministrativePost).HasColumnName("AddressAdministrativePost").HasMaxLength(100);
            a.Property(p => p.Suco).HasColumnName("AddressSuco").HasMaxLength(100);
            a.Property(p => p.StreetAddress).HasColumnName("AddressStreet").HasMaxLength(300);
        });
        builder.Navigation(b => b.RegisteredAddress).IsRequired(false);

        builder.HasIndex(b => b.Status);
        builder.HasIndex(b => b.CreatedAtUtc);
        builder.HasIndex(b => b.ExpirationDateUtc);

        builder.HasMany(b => b.History)
            .WithOne()
            .HasForeignKey(h => h.BusinessRecordId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(b => b.Activities)
            .WithOne()
            .HasForeignKey(a => a.BusinessRecordId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(b => b.Representatives)
            .WithOne()
            .HasForeignKey(r => r.BusinessRecordId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
