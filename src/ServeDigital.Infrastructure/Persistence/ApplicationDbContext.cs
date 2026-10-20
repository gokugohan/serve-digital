using Microsoft.EntityFrameworkCore;

namespace ServeDigital.Infrastructure.Persistence;

/// <summary>
/// Primary database context for SERVE Digital.
/// All entity configurations will be registered here.
/// </summary>
public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Future entity configurations will be applied here.
        // modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}
