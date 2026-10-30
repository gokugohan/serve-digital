using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Infrastructure.Persistence.Configurations;

public class ClassificationHeadingConfiguration : IEntityTypeConfiguration<ClassificationHeading>
{
    public void Configure(EntityTypeBuilder<ClassificationHeading> builder)
    {
        builder.ToTable("ClassificationHeadings", "registry");

        builder.HasKey(h => h.Code);
        builder.Property(h => h.Code).HasMaxLength(3);
        builder.Property(h => h.Level).HasConversion<string>().HasMaxLength(10).IsRequired();
        builder.Property(h => h.Name).HasMaxLength(300).IsRequired();
        builder.Property(h => h.ParentCode).HasMaxLength(3);

        builder.HasIndex(h => h.ParentCode);
    }
}
