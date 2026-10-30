using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.NameReservations.Commands;

/// <summary>
/// Requests a business name. <c>ApproveNow</c> lets an officer at the counter check and issue the
/// certificate in one step; it must only be set for staff.
/// </summary>
public sealed record RequestNameReservationCommand(
    string Name,
    string? HolderName,
    Guid RequestedByUserId,
    bool ApproveNow);

public sealed class RequestNameReservationHandler
{
    private readonly IApplicationDbContext _db;
    private readonly IAuditService _audit;
    private readonly IBusinessNumberGenerator _numbers;
    private readonly NameAvailability _availability;

    public RequestNameReservationHandler(
        IApplicationDbContext db,
        IAuditService audit,
        IBusinessNumberGenerator numbers,
        NameAvailability availability)
    {
        _db = db;
        _audit = audit;
        _numbers = numbers;
        _availability = availability;
    }

    public async Task<NameReservationDto> HandleAsync(
        RequestNameReservationCommand command,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var reservation = new NameReservation(command.Name, command.RequestedByUserId, command.HolderName);

        var conflict = await _availability.ConflictAsync(reservation.NormalizedName, null, now, cancellationToken);
        if (conflict is not null)
            throw new InvalidOperationException($"\"{reservation.Name}\" is not available. {conflict}");

        if (command.ApproveNow)
            reservation.Approve(await _numbers.NextNameCertificateAsync(cancellationToken), command.RequestedByUserId, now);

        _db.NameReservations.Add(reservation);

        await _audit.RecordAsync(
            actionType: command.ApproveNow ? "NameReservation.Issued" : "NameReservation.Requested",
            targetEntityType: "NameReservation",
            targetEntityId: reservation.Id.ToString(),
            actorUserId: command.RequestedByUserId,
            detail: command.ApproveNow
                ? $"Name \"{reservation.Name}\" reserved at the counter; certificate {reservation.CertificateNumber} issued."
                : $"Reservation of name \"{reservation.Name}\" requested.",
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return reservation.ToDto(now);
    }
}
