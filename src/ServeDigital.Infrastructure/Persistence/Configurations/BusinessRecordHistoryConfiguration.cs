using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Infrastructure.Persistence.Configurations;

public class BusinessRecordHistoryConfiguration : IEntityTypeConfiguration<BusinessRecordHistory>
{
    public void Configure(EntityTypeBuilder<BusinessRecordHistory> builder)
    {
        builder.ToTable("BusinessRecordHistories", "registry");

        builder.HasKey(h => h.Id);

        builder.Property(h => h.BusinessRecordId)
            .IsRequired();

        builder.Property(h => h.FieldName)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(h => h.OldValue)
            .HasMaxLength(500)
            .IsRequired(false);

        builder.Property(h => h.NewValue)
            .HasMaxLength(500)
            .IsRequired(false);

        builder.Property(h => h.ChangedByUserId)
            .IsRequired();

        builder.Property(h => h.ChangedAtUtc)
            .IsRequired();

        builder.Property(h => h.ChangeReason)
            .HasMaxLength(2000)
            .IsRequired(false);

        builder.HasIndex(h => h.BusinessRecordId);
        builder.HasIndex(h => h.ChangedAtUtc);
    }
}
