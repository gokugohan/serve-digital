namespace ServeDigital.Domain.Common;

/// <summary>
/// Extends <see cref="Entity"/> with standard audit columns.
/// The interceptor <c>AuditableEntityInterceptor</c> populates timestamps automatically.
/// <c>CreatedByUserId</c> and <c>UpdatedByUserId</c> must be set by the application layer
/// using the current authenticated user's identity.
/// </summary>
public abstract class AuditableEntity : Entity
{
    public DateTime CreatedAtUtc { get; set; }
    public Guid? CreatedByUserId { get; set; }

    public DateTime UpdatedAtUtc { get; set; }
    public Guid? UpdatedByUserId { get; set; }
}
