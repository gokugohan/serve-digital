using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServeDigital.Domain.CaseManagement;

namespace ServeDigital.Infrastructure.Persistence.Configurations;

public class CompletenessReviewConfiguration : IEntityTypeConfiguration<CompletenessReview>
{
    public void Configure(EntityTypeBuilder<CompletenessReview> builder)
    {
        builder.ToTable("CompletenessReviews", "cases");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.CaseId).IsRequired();
        builder.Property(r => r.ReviewerUserId).IsRequired();
        builder.Property(r => r.ReviewedAtUtc).IsRequired();

        builder.Property(r => r.Outcome)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(r => r.Notes)
            .HasMaxLength(1000)
            .IsRequired(false);

        builder.HasIndex(r => r.CaseId);
    }
}
