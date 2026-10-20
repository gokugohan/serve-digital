namespace ServeDigital.Application.Common.Interfaces;

/// <summary>
/// Abstraction for writing audit events from the Application layer.
/// Implemented in <c>ServeDigital.Infrastructure.Audit.AuditService</c>.
/// </summary>
public interface IAuditService
{
    Task RecordAsync(
        string actionType,
        string targetEntityType,
        string targetEntityId,
        Guid? actorUserId,
        string? correlationId = null,
        string? detail = null,
        CancellationToken cancellationToken = default);

    Task RecordFailureAsync(
        string actionType,
        string targetEntityType,
        string targetEntityId,
        Guid? actorUserId,
        string reason,
        string? correlationId = null,
        CancellationToken cancellationToken = default);
}
