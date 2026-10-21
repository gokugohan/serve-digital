using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServeDigital.Domain.CaseManagement;

namespace ServeDigital.Infrastructure.Persistence.Configurations;

public class DecisionRecordConfiguration : IEntityTypeConfiguration<DecisionRecord>
{
    public void Configure(EntityTypeBuilder<DecisionRecord> builder)
    {
        builder.ToTable("DecisionRecords", "cases");

        builder.HasKey(d => d.Id);

        builder.Property(d => d.CaseId).IsRequired();
        builder.Property(d => d.DecisionMakerUserId).IsRequired();
        builder.Property(d => d.DecidedAtUtc).IsRequired();

        builder.Property(d => d.Outcome)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(d => d.Reasons)
            .HasMaxLength(2000)
            .IsRequired();

        builder.HasIndex(d => d.CaseId);
    }
}
