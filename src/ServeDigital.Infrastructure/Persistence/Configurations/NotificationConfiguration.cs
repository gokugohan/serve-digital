using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServeDigital.Domain.Notifications;

namespace ServeDigital.Infrastructure.Persistence.Configurations;

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications", "operations");

        builder.HasKey(n => n.Id);

        builder.Property(n => n.RecipientUserId).IsRequired();

        builder.Property(n => n.Title)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(n => n.Message)
            .HasMaxLength(2000)
            .IsRequired();

        builder.Property(n => n.Type)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(n => n.IsRead).IsRequired();
        builder.Property(n => n.CreatedAtUtc).IsRequired();
        builder.Property(n => n.ReadAtUtc).IsRequired(false);

        builder.Property(n => n.RelatedEntityType)
            .HasMaxLength(100)
            .IsRequired(false);

        builder.Property(n => n.RelatedEntityId)
            .HasMaxLength(100)
            .IsRequired(false);

        builder.HasIndex(n => new { n.RecipientUserId, n.IsRead });
        builder.HasIndex(n => n.CreatedAtUtc);
    }
}
