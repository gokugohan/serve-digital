namespace ServeDigital.Domain.Governance;

/// <summary>
/// Process rules SERVE can switch on or off without a new release. There is one row; until an
/// administrator changes something it does not exist and every rule applies.
/// </summary>
public sealed class ProcessSettings
{
    public const int SingletonId = 1;

    public int Id { get; private set; } = SingletonId;

    /// <summary>A change of business name needs a valid name certificate (CAF), like a new registration.</summary>
    public bool RequireNameCertificateForNameChange { get; private set; } = true;

    /// <summary>The registration certificate must be issued before the business is activated.</summary>
    public bool RequireCertificateBeforeActivation { get; private set; } = true;

    public DateTime? UpdatedAtUtc { get; private set; }
    public Guid? UpdatedByUserId { get; private set; }

    public void Update(bool requireNameCertificateForNameChange, bool requireCertificateBeforeActivation, Guid actorUserId)
    {
        if (actorUserId == Guid.Empty)
            throw new ArgumentException("Actor must not be empty.", nameof(actorUserId));
        RequireNameCertificateForNameChange = requireNameCertificateForNameChange;
        RequireCertificateBeforeActivation = requireCertificateBeforeActivation;
        UpdatedAtUtc = DateTime.UtcNow;
        UpdatedByUserId = actorUserId;
    }
}
