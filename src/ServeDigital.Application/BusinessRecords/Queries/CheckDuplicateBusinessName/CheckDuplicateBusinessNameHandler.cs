using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.BusinessRecords.Queries.CheckDuplicateBusinessName;

/// <summary>
/// Finds existing businesses whose names may be confused with a proposed name (Doc 05 FR-011).
/// Results are alerts for an officer to review; nothing is merged or blocked.
/// </summary>
public sealed class CheckDuplicateBusinessNameHandler
{
    private const int MaxResults = 10;

    private readonly IApplicationDbContext _db;

    public CheckDuplicateBusinessNameHandler(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<DuplicateBusinessRecordDto>> HandleAsync(
        CheckDuplicateBusinessNameQuery query,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query.LegalName))
            return Array.Empty<DuplicateBusinessRecordDto>();

        var exact = query.LegalName.Trim().ToLower();
        var core = BusinessName.Distinctive(query.LegalName);

        // Too little distinctive text to compare safely: fall back to an exact match only
        var candidates = core.Length < 3
            ? _db.BusinessRecords.Where(b => b.LegalName.ToLower() == exact)
            : _db.BusinessRecords.Where(b =>
                b.LegalName.ToLower() == exact ||
                b.LegalName.ToLower().Contains(core) ||
                core.Contains(b.LegalName.ToLower()));

        var rows = await candidates
            .AsNoTracking()
            .OrderBy(b => b.LegalName)
            .Take(MaxResults * 5)
            .Select(b => new DuplicateBusinessRecordDto(
                b.Id,
                b.BusinessNumber,
                b.LegalName,
                b.BusinessType.ToString(),
                b.Status.ToString(),
                b.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        // Closest matches first: same distinctive name, then names that contain it
        return rows
            .OrderByDescending(r => BusinessName.Distinctive(r.LegalName) == core)
            .ThenBy(r => Math.Abs(r.LegalName.Length - query.LegalName.Trim().Length))
            .Take(MaxResults)
            .ToList();
    }
}
