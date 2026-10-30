using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Infrastructure.Persistence.Configurations;

public class BusinessRepresentativeConfiguration : IEntityTypeConfiguration<BusinessRepresentative>
{
    public void Configure(EntityTypeBuilder<BusinessRepresentative> builder)
    {
        builder.ToTable("BusinessRepresentatives", "registry");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.FullName)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(r => r.IdentificationNumber)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(r => r.Role)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(r => r.IsActive)
            .IsRequired();

        builder.Property(r => r.AppointedDate)
            .IsRequired();

        builder.Property(r => r.RevokedDate)
            .IsRequired(false);

        builder.Property(r => r.CapitalContribution).HasPrecision(18, 2);
        builder.Property(r => r.IdentificationType).HasMaxLength(50);
        builder.Property(r => r.Nationality).HasMaxLength(100);
        builder.Property(r => r.CivilStatus).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.PersonalTaxIdentificationNumber).HasMaxLength(50);
        builder.Property(r => r.PhoneNumber).HasMaxLength(50);

        builder.Property(r => r.Notes)
            .HasMaxLength(1000)
            .IsRequired(false);

        builder.HasIndex(r => r.BusinessRecordId);
        builder.HasIndex(r => r.IdentificationNumber);
    }
}
