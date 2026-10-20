namespace ServeDigital.Domain.Common;

/// <summary>
/// Abstract base for all domain entities.
/// Provides a strongly-typed Guid primary key.
///
/// <para>
/// Optimistic concurrency (via PostgreSQL xmin or a shadow rowversion column)
/// will be added in a follow-up migration once the correct Npgsql 10 extension
/// method is confirmed. Do not add a public Version property until the EF
/// configuration is in place — unmapped uint properties cause EF warnings.
/// </para>
/// </summary>
public abstract class Entity
{
    public Guid Id { get; protected set; } = Guid.NewGuid();
}
