using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.Notifications;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.NameReservations.Commands;

/// <summary>Approves (issuing a certificate) or rejects a pending name request.</summary>
public sealed record DecideNameReservationCommand(Guid Id, bool Approve, string? Reason, Guid OfficerUserId);

public sealed class DecideNameReservationHandler
{
    private readonly IApplicationDbContext _db;
    private readonly IAuditService _audit;
    private readonly IBusinessNumberGenerator _numbers;
    private readonly NameAvailability _availability;
    private readonly INotificationService _notifications;

    public DecideNameReservationHandler(
        IApplicationDbContext db,
        IAuditService audit,
        IBusinessNumberGenerator numbers,
        NameAvailability availability,
        INotificationService notifications)
    {
        _db = db;
        _audit = audit;
        _numbers = numbers;
        _availability = availability;
        _notifications = notifications;
    }

    public async Task<NameReservationDto> HandleAsync(
        DecideNameReservationCommand command,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var reservation = await _db.NameReservations.FirstOrDefaultAsync(r => r.Id == command.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"Name request '{command.Id}' was not found.");

        if (command.Approve)
        {
            // A business may have registered the name since the request was made
            var conflict = await _availability.ConflictAsync(reservation.NormalizedName, reservation.Id, now, cancellationToken);
            if (conflict is not null)
                throw new InvalidOperationException($"\"{reservation.Name}\" can no longer be approved. {conflict}");

            reservation.Approve(await _numbers.NextNameCertificateAsync(cancellationToken), command.OfficerUserId, now);
        }
        else
        {
            reservation.Reject(command.Reason ?? string.Empty, command.OfficerUserId, now);
        }

        await _audit.RecordAsync(
            actionType: command.Approve ? "NameReservation.Approved" : "NameReservation.Rejected",
            targetEntityType: "NameReservation",
            targetEntityId: reservation.Id.ToString(),
            actorUserId: command.OfficerUserId,
            detail: command.Approve
                ? $"Name \"{reservation.Name}\" approved; certificate {reservation.CertificateNumber} valid until {reservation.ExpiresAtUtc:yyyy-MM-dd}."
                : $"Name \"{reservation.Name}\" rejected: {reservation.RejectionReason}",
            cancellationToken: cancellationToken);

        if (reservation.RequestedByUserId != command.OfficerUserId)
        {
            await _notifications.SendAsync(
                reservation.RequestedByUserId,
                command.Approve ? "Business name approved" : "Business name not approved",
                command.Approve
                    ? $"\"{reservation.Name}\" is reserved for you. Certificate {reservation.CertificateNumber} is valid until {reservation.ExpiresAtUtc:d MMM yyyy}; submit your registration before then."
                    : $"\"{reservation.Name}\" was not approved: {reservation.RejectionReason}",
                command.Approve ? NotificationType.Information : NotificationType.Warning,
                "NameReservation",
                reservation.Id.ToString(),
                cancellationToken);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return reservation.ToDto(now);
    }
}
