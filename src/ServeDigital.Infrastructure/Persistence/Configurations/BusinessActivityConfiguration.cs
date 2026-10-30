using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Infrastructure.Persistence.Configurations;

public class BusinessActivityConfiguration : IEntityTypeConfiguration<BusinessActivity>
{
    public void Configure(EntityTypeBuilder<BusinessActivity> builder)
    {
        builder.ToTable("BusinessActivities", "registry");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.EconomicActivityId)
            .IsRequired();

        builder.Property(a => a.ActivityCode)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(a => a.Description)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(a => a.IsPrimary)
            .IsRequired();

        builder.Property(a => a.StartDate)
            .IsRequired();

        builder.Property(a => a.EndDate)
            .IsRequired(false);

        builder.HasIndex(a => a.BusinessRecordId);
        builder.HasIndex(a => new { a.BusinessRecordId, a.ActivityCode });
    }
}
