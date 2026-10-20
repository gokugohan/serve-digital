namespace ServeDigital.Domain.Governance;

/// <summary>
/// An immutable audit log entry capturing a significant action taken in the system.
///
/// <para>
/// AuditEvent records must never be updated or deleted after creation.
/// They are append-only and provide the authoritative activity history.
/// </para>
///
/// <para>
/// Passwords, session secrets, access tokens, and other credentials must never
/// appear in audit records. See Doc 06 §7.6.
/// </para>
/// </summary>
public class AuditEvent
{
    // Private constructor — use the factory method.
    private AuditEvent() { }

    /// <summary>
    /// Creates a new audit event. All parameters are required.
    /// </summary>
    public static AuditEvent Create(
        string actionType,
        string targetEntityType,
        string targetEntityId,
        string outcome,
        Guid? actorUserId,
        string? correlationId = null,
        string? detail = null)
    {
        if (string.IsNullOrWhiteSpace(actionType))
            throw new ArgumentException("Action type is required.", nameof(actionType));
        if (string.IsNullOrWhiteSpace(targetEntityType))
            throw new ArgumentException("Target entity type is required.", nameof(targetEntityType));
        if (string.IsNullOrWhiteSpace(targetEntityId))
            throw new ArgumentException("Target entity ID is required.", nameof(targetEntityId));
        if (string.IsNullOrWhiteSpace(outcome))
            throw new ArgumentException("Outcome is required.", nameof(outcome));

        return new AuditEvent
        {
            Id = Guid.NewGuid(),
            OccurredAtUtc = DateTime.UtcNow,
            ActionType = actionType,
            TargetEntityType = targetEntityType,
            TargetEntityId = targetEntityId,
            Outcome = outcome,
            ActorUserId = actorUserId,
            CorrelationId = correlationId,
            Detail = detail,
        };
    }

    // ── Properties ────────────────────────────────────────────────────────────

    public Guid Id { get; private set; }

    /// <summary>UTC timestamp when the event occurred.</summary>
    public DateTime OccurredAtUtc { get; private set; }

    /// <summary>The type of action performed (e.g., "BusinessRecord.Created").</summary>
    public string ActionType { get; private set; } = string.Empty;

    /// <summary>The domain entity type affected (e.g., "BusinessRecord").</summary>
    public string TargetEntityType { get; private set; } = string.Empty;

    /// <summary>The string representation of the affected entity's identifier.</summary>
    public string TargetEntityId { get; private set; } = string.Empty;

    /// <summary>The outcome of the action (e.g., "Success", "Failure").</summary>
    public string Outcome { get; private set; } = string.Empty;

    /// <summary>The authenticated user who performed the action. Null for system-initiated events.</summary>
    public Guid? ActorUserId { get; private set; }

    /// <summary>Optional correlation identifier linking related events across a request or transaction.</summary>
    public string? CorrelationId { get; private set; }

    /// <summary>
    /// Optional summary of relevant changed fields or other approved audit detail.
    /// Must not contain passwords, tokens, or other sensitive credentials.
    /// </summary>
    public string? Detail { get; private set; }
}
