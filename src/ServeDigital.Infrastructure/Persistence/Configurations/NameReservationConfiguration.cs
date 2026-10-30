using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Infrastructure.Persistence.Configurations;

public class NameReservationConfiguration : IEntityTypeConfiguration<NameReservation>
{
    public void Configure(EntityTypeBuilder<NameReservation> builder)
    {
        builder.ToTable("NameReservations", "registry");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Name).HasMaxLength(200).IsRequired();
        builder.Property(r => r.NormalizedName).HasMaxLength(200).IsRequired();
        builder.Property(r => r.HolderName).HasMaxLength(200);
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(r => r.CertificateNumber).HasMaxLength(30);
        builder.Property(r => r.RejectionReason).HasMaxLength(1000);

        builder.HasIndex(r => r.NormalizedName);
        builder.HasIndex(r => r.Status);
        builder.HasIndex(r => r.RequestedByUserId);
        builder.HasIndex(r => r.CaseId);
        builder.HasIndex(r => r.CertificateNumber)
            .IsUnique()
            .HasFilter("\"CertificateNumber\" IS NOT NULL");
    }
}
