using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServeDigital.Domain.CaseManagement;

namespace ServeDigital.Infrastructure.Persistence.Configurations;

public class CaseStatusHistoryConfiguration : IEntityTypeConfiguration<CaseStatusHistory>
{
    public void Configure(EntityTypeBuilder<CaseStatusHistory> builder)
    {
        builder.ToTable("CaseStatusHistories", "cases");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.CaseId).IsRequired();

        builder.Property(s => s.FromStatus)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(s => s.ToStatus)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(s => s.ChangedByUserId).IsRequired();
        builder.Property(s => s.ChangedAtUtc).IsRequired();

        builder.Property(s => s.Reason)
            .HasMaxLength(1000)
            .IsRequired(false);

        builder.HasIndex(s => s.CaseId);
        builder.HasIndex(s => s.ChangedAtUtc);
    }
}
