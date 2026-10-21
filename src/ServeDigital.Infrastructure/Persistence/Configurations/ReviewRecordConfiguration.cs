using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServeDigital.Domain.CaseManagement;

namespace ServeDigital.Infrastructure.Persistence.Configurations;

public class ReviewRecordConfiguration : IEntityTypeConfiguration<ReviewRecord>
{
    public void Configure(EntityTypeBuilder<ReviewRecord> builder)
    {
        builder.ToTable("ReviewRecords", "cases");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.CaseId).IsRequired();
        builder.Property(r => r.ReviewerUserId).IsRequired();
        builder.Property(r => r.ReviewedAtUtc).IsRequired();

        builder.Property(r => r.Findings)
            .HasMaxLength(4000)
            .IsRequired();

        builder.Property(r => r.Recommendation)
            .HasMaxLength(1000)
            .IsRequired(false);

        builder.HasIndex(r => r.CaseId);
    }
}
