using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.NameReservations.Queries;

/// <summary>Public name check: registered businesses and reserved names. No personal data.</summary>
public sealed record SearchPublicNamesQuery(string SearchTerm);

/// <summary><c>Kind</c> is "Registered" or "Reserved"; <c>ReservedUntilUtc</c> is set for reserved names.</summary>
public sealed record PublicNameDto(string Name, string Kind, DateTime? ReservedUntilUtc);

/// <summary><c>Available</c> is false when the searched name clashes with a registered or reserved name.</summary>
public sealed record PublicNameSearchResult(string SearchTerm, bool Available, IReadOnlyList<PublicNameDto> Matches);

public sealed class SearchPublicNamesHandler
{
    private const int MaxResults = 20;
    private readonly IApplicationDbContext _db;
    private readonly NameAvailability _availability;

    public SearchPublicNamesHandler(IApplicationDbContext db, NameAvailability availability)
    {
        _db = db;
        _availability = availability;
    }

    public async Task<PublicNameSearchResult> HandleAsync(
        SearchPublicNamesQuery query,
        CancellationToken cancellationToken = default)
    {
        var term = query.SearchTerm.Trim();
        var distinctive = BusinessName.Distinctive(term);
        if (distinctive.Length < 2)
            return new PublicNameSearchResult(term, false, []);

        var now = DateTime.UtcNow;
        var word = distinctive.Split(' ')[0];

        // Registered names are compared on their distinctive form in memory, so look at a wider set first
        var registered = await _db.BusinessRecords
            .AsNoTracking()
            .Where(b => (b.Status == BusinessStatus.Active || b.Status == BusinessStatus.Suspended) &&
                        b.LegalName.ToLower().Contains(word))
            .OrderBy(b => b.LegalName)
            .Take(MaxResults * 10)
            .Select(b => new PublicNameDto(b.LegalName, "Registered", null))
            .ToListAsync(cancellationToken);

        // Pending requests block the name but are not published until approved. An exact match is always
        // shown, however many similar names there are.
        var approved = _availability.LiveReservations(now)
            .AsNoTracking()
            .Where(r => r.Status == NameReservationStatus.Approved);
        var reservedExact = await approved
            .Where(r => r.NormalizedName == distinctive)
            .Select(r => new PublicNameDto(r.Name, "Reserved", r.ExpiresAtUtc))
            .ToListAsync(cancellationToken);
        var reservedSimilar = await approved
            .Where(r => r.NormalizedName != distinctive && r.NormalizedName.Contains(word))
            .OrderBy(r => r.Name)
            .Take(MaxResults)
            .Select(r => new PublicNameDto(r.Name, "Reserved", r.ExpiresAtUtc))
            .ToListAsync(cancellationToken);
        var reserved = reservedExact.Concat(reservedSimilar);

        var available = await _availability.ConflictAsync(distinctive, null, now, cancellationToken) is null;
        var matches = registered.Concat(reserved)
            .OrderByDescending(m => BusinessName.Distinctive(m.Name) == distinctive)
            .ThenBy(m => m.Name)
            .Take(MaxResults)
            .ToList();

        return new PublicNameSearchResult(term, available, matches);
    }
}
