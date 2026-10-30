using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.NameReservations;

/// <summary>
/// A name request as seen by staff and its requester. <c>State</c> is one of Pending, Valid,
/// InUse (held by an application being processed), Used, Expired or Rejected.
/// </summary>
public sealed record NameReservationDto(
    Guid Id,
    string Name,
    string? HolderName,
    Guid RequestedByUserId,
    DateTime RequestedAtUtc,
    string State,
    string? CertificateNumber,
    Guid? DecidedByUserId,
    DateTime? DecidedAtUtc,
    DateTime? ExpiresAtUtc,
    string? RejectionReason,
    Guid? CaseId);

public static class NameReservationMapping
{
    public static string StateAt(this NameReservation r, DateTime utcNow) => r.Status switch
    {
        NameReservationStatus.Pending => "Pending",
        NameReservationStatus.Rejected => "Rejected",
        _ when r.ConsumedAtUtc is not null => "Used",
        _ when r.ExpiresAtUtc <= utcNow => "Expired",
        _ when r.CaseId is not null => "InUse",
        _ => "Valid",
    };

    public static NameReservationDto ToDto(this NameReservation r, DateTime utcNow) => new(
        r.Id,
        r.Name,
        r.HolderName,
        r.RequestedByUserId,
        r.RequestedAtUtc,
        r.StateAt(utcNow),
        r.CertificateNumber,
        r.DecidedByUserId,
        r.DecidedAtUtc,
        r.ExpiresAtUtc,
        r.RejectionReason,
        r.CaseId);
}
