using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServeDigital.Domain.CaseManagement;

namespace ServeDigital.Infrastructure.Persistence.Configurations;

public class CaseAssignmentConfiguration : IEntityTypeConfiguration<CaseAssignment>
{
    public void Configure(EntityTypeBuilder<CaseAssignment> builder)
    {
        builder.ToTable("CaseAssignments", "cases");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.CaseId).IsRequired();
        builder.Property(a => a.AssignedToUserId).IsRequired();
        builder.Property(a => a.AssignedByUserId).IsRequired();
        builder.Property(a => a.AssignedAtUtc).IsRequired();

        builder.Property(a => a.Notes)
            .HasMaxLength(1000)
            .IsRequired(false);

        builder.HasIndex(a => a.CaseId);
        builder.HasIndex(a => a.AssignedToUserId);
    }
}
