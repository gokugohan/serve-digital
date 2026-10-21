using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServeDigital.Domain.CaseManagement;

namespace ServeDigital.Infrastructure.Persistence.Configurations;

public class CorrectionRequestConfiguration : IEntityTypeConfiguration<CorrectionRequest>
{
    public void Configure(EntityTypeBuilder<CorrectionRequest> builder)
    {
        builder.ToTable("CorrectionRequests", "cases");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.CaseId).IsRequired();
        builder.Property(r => r.RequestedByUserId).IsRequired();
        builder.Property(r => r.RequestedAtUtc).IsRequired();

        builder.Property(r => r.Instructions)
            .HasMaxLength(2000)
            .IsRequired();

        builder.HasIndex(r => r.CaseId);

        builder.HasMany(r => r.Items)
            .WithOne()
            .HasForeignKey(i => i.CorrectionRequestId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
