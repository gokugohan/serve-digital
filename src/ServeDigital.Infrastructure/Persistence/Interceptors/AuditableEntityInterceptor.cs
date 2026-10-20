using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using ServeDigital.Domain.Common;

namespace ServeDigital.Infrastructure.Persistence.Interceptors;

/// <summary>
/// EF Core save-changes interceptor that automatically sets <c>CreatedAtUtc</c>
/// and <c>UpdatedAtUtc</c> on all <see cref="AuditableEntity"/> instances before
/// they are persisted.
///
/// <para>
/// This interceptor only manages timestamps. The application layer is responsible
/// for setting <c>CreatedByUserId</c> and <c>UpdatedByUserId</c> using the
/// authenticated user's identity before calling <c>SaveChangesAsync</c>.
/// </para>
/// </summary>
public sealed class AuditableEntityInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        UpdateTimestamps(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        UpdateTimestamps(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void UpdateTimestamps(DbContext? context)
    {
        if (context is null) return;

        var now = DateTime.UtcNow;

        foreach (var entry in context.ChangeTracker.Entries<AuditableEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAtUtc = now;
                entry.Entity.UpdatedAtUtc = now;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAtUtc = now;
            }
        }
    }
}
