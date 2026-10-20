using Microsoft.EntityFrameworkCore;
using ServeDigital.Domain.Governance;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.Common.Interfaces;

/// <summary>
/// Abstraction over the EF Core DbContext exposed to the Application layer.
/// Keeps the Application layer independent of Infrastructure implementation details.
/// </summary>
public interface IApplicationDbContext
{
    DbSet<BusinessRecord> BusinessRecords { get; }
    DbSet<AuditEvent> AuditEvents { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
