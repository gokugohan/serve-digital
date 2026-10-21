using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServeDigital.Domain.Documents;

namespace ServeDigital.Infrastructure.Persistence.Configurations;

public class DocumentVersionConfiguration : IEntityTypeConfiguration<DocumentVersion>
{
    public void Configure(EntityTypeBuilder<DocumentVersion> builder)
    {
        builder.ToTable("DocumentVersions", "documents");

        builder.HasKey(v => v.Id);

        builder.Property(v => v.DocumentId).IsRequired();
        builder.Property(v => v.VersionNumber).IsRequired();

        builder.Property(v => v.FileName)
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(v => v.ContentType)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(v => v.FileSizeBytes).IsRequired();

        builder.Property(v => v.StoragePath)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(v => v.Sha256Checksum)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(v => v.UploadedAtUtc).IsRequired();
        builder.Property(v => v.UploadedByUserId).IsRequired();

        builder.HasIndex(v => new { v.DocumentId, v.VersionNumber }).IsUnique();
        builder.HasIndex(v => v.UploadedAtUtc);
    }
}
