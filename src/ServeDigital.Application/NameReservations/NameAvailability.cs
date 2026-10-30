using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.CaseManagement;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.NameReservations;

/// <summary>
/// Admissibility of business names, and matching of name certificates (CAF) to applications.
/// Names clash when their distinctive part (<see cref="BusinessName.Distinctive"/>) is equal.
/// </summary>
public sealed class NameAvailability
{
    private readonly IApplicationDbContext _db;

    public NameAvailability(IApplicationDbContext db)
    {
        _db = db;
    }

    /// <summary>Why the name cannot be reserved, or null when it is available.</summary>
    public async Task<string?> ConflictAsync(
        string distinctiveName,
        Guid? excludeReservationId,
        DateTime utcNow,
        CancellationToken cancellationToken = default)
    {
        var registered = await RegisteredNameAsync(distinctiveName, cancellationToken);
        if (registered is not null)
            return $"A registered business is already called \"{registered}\".";

        var reserved = await LiveReservations(utcNow)
            .AnyAsync(r => r.NormalizedName == distinctiveName && r.Id != excludeReservationId, cancellationToken);
        return reserved ? "The name is already reserved or awaiting a decision." : null;
    }

    /// <summary>Reservations that block the name for others: awaiting a decision, or approved and still valid.</summary>
    public IQueryable<NameReservation> LiveReservations(DateTime utcNow) =>
        _db.NameReservations.Where(r =>
            r.Status == NameReservationStatus.Pending ||
            (r.Status == NameReservationStatus.Approved && r.ConsumedAtUtc == null && r.ExpiresAtUtc > utcNow));

    /// <summary>
    /// The certificate a new registration uses: the one it already holds, else a valid unused certificate
    /// for the same name. Online, the certificate must belong to the applicant; at the counter the
    /// applicant has no account, so any matching certificate can be presented.
    /// </summary>
    public async Task<NameReservation?> CertificateForAsync(
        RegistrationCase registrationCase,
        DateTime utcNow,
        CancellationToken cancellationToken = default)
    {
        var name = BusinessName.Distinctive(registrationCase.LegalName);

        var held = await _db.NameReservations.FirstOrDefaultAsync(
            r => r.CaseId == registrationCase.Id && r.ConsumedAtUtc == null, cancellationToken);
        if (held is not null && held.NormalizedName == name && held.IsValidAt(utcNow))
            return held;

        var candidates = _db.NameReservations.Where(r =>
            r.NormalizedName == name &&
            r.CaseId == null &&
            r.Status == NameReservationStatus.Approved &&
            r.ConsumedAtUtc == null &&
            r.ExpiresAtUtc > utcNow);
        if (registrationCase.IntakeChannel != IntakeChannel.Counter)
            candidates = candidates.Where(r => r.RequestedByUserId == registrationCase.ApplicantId);

        return await candidates.OrderByDescending(r => r.ExpiresAtUtc).FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<string?> RegisteredNameAsync(string distinctiveName, CancellationToken cancellationToken)
    {
        // Narrow in SQL by the first distinctive word, then compare the full distinctive form in memory
        var firstWord = distinctiveName.Split(' ')[0];
        var candidates = await _db.BusinessRecords
            .AsNoTracking()
            .Where(b => b.Status != BusinessStatus.Cancelled &&
                        b.Status != BusinessStatus.Revoked &&
                        b.Status != BusinessStatus.Archived &&
                        b.LegalName.ToLower().Contains(firstWord))
            .Select(b => b.LegalName)
            .ToListAsync(cancellationToken);
        return candidates.FirstOrDefault(n => BusinessName.Distinctive(n) == distinctiveName);
    }
}
