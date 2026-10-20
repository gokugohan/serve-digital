using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServeDigital.Domain.Governance;

namespace ServeDigital.Infrastructure.Persistence.Configurations;

public class AuditEventConfiguration : IEntityTypeConfiguration<AuditEvent>
{
    public void Configure(EntityTypeBuilder<AuditEvent> builder)
    {
        builder.ToTable("AuditEvents", "governance");

        builder.HasKey(a => a.Id);

        // AuditEvents are immutable — no concurrency token needed (never updated)
        builder.Property(a => a.OccurredAtUtc).IsRequired();

        builder.Property(a => a.ActionType)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(a => a.TargetEntityType)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(a => a.TargetEntityId)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(a => a.Outcome)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(a => a.ActorUserId).IsRequired(false);

        builder.Property(a => a.CorrelationId)
            .HasMaxLength(100)
            .IsRequired(false);

        builder.Property(a => a.Detail)
            .HasMaxLength(2000)
            .IsRequired(false);

        // Indexes to support audit searches
        builder.HasIndex(a => a.OccurredAtUtc);
        builder.HasIndex(a => a.ActorUserId);
        builder.HasIndex(a => new { a.TargetEntityType, a.TargetEntityId });
        builder.HasIndex(a => a.ActionType);
    }
}
