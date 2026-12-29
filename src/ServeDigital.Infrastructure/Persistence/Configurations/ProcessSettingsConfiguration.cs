using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServeDigital.Domain.Governance;

namespace ServeDigital.Infrastructure.Persistence.Configurations;

public class ProcessSettingsConfiguration : IEntityTypeConfiguration<ProcessSettings>
{
    public void Configure(EntityTypeBuilder<ProcessSettings> builder)
    {
        builder.ToTable("ProcessSettings", "governance",
            t => t.HasCheckConstraint("CK_ProcessSettings_Singleton", $"\"Id\" = {ProcessSettings.SingletonId}"));
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();
    }
}
