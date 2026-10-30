using ServeDigital.Domain.Common;

namespace ServeDigital.Domain.Registry;

public enum NameReservationStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3,
}

/// <summary>
/// A request to reserve a business name. Approval issues a Certificate of Admissibility (CAF),
/// valid for <see cref="ValidityDays"/> days, which a new registration must hold to be submitted.
/// While an application is processed the certificate is held by it; approval of the application
/// consumes it, rejection releases it.
/// </summary>
public sealed class NameReservation : Entity
{
    public const int ValidityDays = 60;

    public string Name { get; private set; } = string.Empty;
    public string NormalizedName { get; private set; } = string.Empty;
    /// <summary>Who the certificate is issued to, when requested at the counter for a walk-in applicant.</summary>
    public string? HolderName { get; private set; }
    public Guid RequestedByUserId { get; private set; }
    public DateTime RequestedAtUtc { get; private set; }
    public NameReservationStatus Status { get; private set; }
    public string? CertificateNumber { get; private set; }
    public Guid? DecidedByUserId { get; private set; }
    public DateTime? DecidedAtUtc { get; private set; }
    public DateTime? ExpiresAtUtc { get; private set; }
    public string? RejectionReason { get; private set; }
    /// <summary>The application currently holding (or that consumed) the certificate.</summary>
    public Guid? CaseId { get; private set; }
    public DateTime? ConsumedAtUtc { get; private set; }

    private NameReservation() { } // EF Core

    public NameReservation(string name, Guid requestedByUserId, string? holderName = null)
    {
        Name = Guard.Required(name, nameof(name), 200);
        NormalizedName = BusinessName.Distinctive(Name);
        if (NormalizedName.Length == 0)
            throw new ArgumentException("The name needs a distinctive part, not only a legal form such as \"Lda\".", nameof(name));
        if (requestedByUserId == Guid.Empty)
            throw new ArgumentException("Requester must not be empty.", nameof(requestedByUserId));

        HolderName = Guard.Optional(holderName, nameof(holderName), 200);
        RequestedByUserId = requestedByUserId;
        RequestedAtUtc = DateTime.UtcNow;
        Status = NameReservationStatus.Pending;
    }

    /// <summary>An approved certificate that has not expired and has not been used by an approved registration.</summary>
    public bool IsValidAt(DateTime utcNow) =>
        Status == NameReservationStatus.Approved && ExpiresAtUtc > utcNow && ConsumedAtUtc is null;

    public void Approve(string certificateNumber, Guid officerUserId, DateTime utcNow)
    {
        EnsurePending();
        CertificateNumber = Guard.Required(certificateNumber, nameof(certificateNumber), 30);
        Status = NameReservationStatus.Approved;
        DecidedByUserId = officerUserId;
        DecidedAtUtc = utcNow;
        ExpiresAtUtc = utcNow.AddDays(ValidityDays);
    }

    public void Reject(string reason, Guid officerUserId, DateTime utcNow)
    {
        EnsurePending();
        RejectionReason = Guard.Required(reason, nameof(reason), 1000);
        Status = NameReservationStatus.Rejected;
        DecidedByUserId = officerUserId;
        DecidedAtUtc = utcNow;
    }

    /// <summary>Holds the certificate for an application being submitted.</summary>
    public void HoldFor(Guid caseId, DateTime utcNow)
    {
        if (!IsValidAt(utcNow))
            throw new InvalidOperationException($"Name certificate {CertificateNumber} is no longer valid.");
        if (CaseId is not null && CaseId != caseId)
            throw new InvalidOperationException($"Name certificate {CertificateNumber} is already used by another application.");
        CaseId = caseId;
    }

    /// <summary>Frees the certificate when its application is rejected, so it can be used again while valid.</summary>
    public void Release() => CaseId = null;

    public void Consume(Guid caseId, DateTime utcNow)
    {
        CaseId = caseId;
        ConsumedAtUtc = utcNow;
    }

    private void EnsurePending()
    {
        if (Status != NameReservationStatus.Pending)
            throw new InvalidOperationException($"This name request has already been {Status.ToString().ToLowerInvariant()}.");
    }
}
