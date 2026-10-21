using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServeDigital.Domain.CaseManagement;

namespace ServeDigital.Infrastructure.Persistence.Configurations;

public class CorrectionItemConfiguration : IEntityTypeConfiguration<CorrectionItem>
{
    public void Configure(EntityTypeBuilder<CorrectionItem> builder)
    {
        builder.ToTable("CorrectionItems", "cases");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.CorrectionRequestId).IsRequired();

        builder.Property(i => i.FieldOrDocument)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(i => i.Description)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(i => i.Status)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.HasIndex(i => i.CorrectionRequestId);
    }
}
