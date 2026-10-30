using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Infrastructure.Persistence.Configurations;

public class EconomicActivityConfiguration : IEntityTypeConfiguration<EconomicActivity>
{
    public void Configure(EntityTypeBuilder<EconomicActivity> builder)
    {
        builder.ToTable("EconomicActivities", "registry");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Code)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(a => a.Name)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(a => a.SectionCode).HasMaxLength(1).IsRequired();
        builder.Property(a => a.SectionName).HasMaxLength(200).IsRequired();
        builder.Property(a => a.GroupCode).HasMaxLength(3).IsRequired();
        builder.Ignore(a => a.DivisionCode);

        builder.Property(a => a.IsActive)
            .IsRequired();

        builder.Property(a => a.LicensingAuthority).HasMaxLength(200);
        builder.Property(a => a.RiskLevel).HasConversion<string>().HasMaxLength(20).IsRequired();

        builder.Property(a => a.CreatedAtUtc)
            .IsRequired();

        builder.Property(a => a.UpdatedAtUtc)
            .IsRequired();

        builder.HasIndex(a => a.Code).IsUnique();
        builder.HasIndex(a => a.IsActive);
        builder.HasIndex(a => a.SectionCode);
        builder.HasIndex(a => a.GroupCode);
    }
}
