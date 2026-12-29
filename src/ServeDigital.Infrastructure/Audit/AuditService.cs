using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.Governance;

namespace ServeDigital.Infrastructure.Audit;

/// <summary>
/// Writes <see cref="AuditEvent"/> records to the database via <see cref="IApplicationDbContext"/>.
/// Injected into application command handlers that must produce an audit trail.
///
/// <para>
/// The caller is responsible for calling <c>SaveChangesAsync</c> on the context
/// after recording audit events, typically within the same unit of work as the
/// business operation, to ensure atomicity.
/// </para>
/// </summary>
public class AuditService : IAuditService
{
    private readonly IApplicationDbContext _db;

    public AuditService(IApplicationDbContext db)
    {
        _db = db;
    }

    /// <summary>The audited record keeps the full text; an over-long summary must not make the action fail.</summary>
    private static string? Clip(string? detail) => detail is { Length: > 2000 } ? $"{detail[..1999]}…" : detail;

    /// <summary>Records a successful action against a domain entity.</summary>
    public async Task RecordAsync(
        string actionType,
        string targetEntityType,
        string targetEntityId,
        Guid? actorUserId,
        string? correlationId = null,
        string? detail = null,
        CancellationToken cancellationToken = default)
    {
        var auditEvent = AuditEvent.Create(
            actionType: actionType,
            targetEntityType: targetEntityType,
            targetEntityId: targetEntityId,
            outcome: "Success",
            actorUserId: actorUserId,
            correlationId: correlationId,
            detail: Clip(detail));

        await _db.AuditEvents.AddAsync(auditEvent, cancellationToken);
    }

    /// <summary>Records a failed or rejected action.</summary>
    public async Task RecordFailureAsync(
        string actionType,
        string targetEntityType,
        string targetEntityId,
        Guid? actorUserId,
        string reason,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        var auditEvent = AuditEvent.Create(
            actionType: actionType,
            targetEntityType: targetEntityType,
            targetEntityId: targetEntityId,
            outcome: "Failure",
            actorUserId: actorUserId,
            correlationId: correlationId,
            detail: Clip(reason));

        await _db.AuditEvents.AddAsync(auditEvent, cancellationToken);
    }
}
