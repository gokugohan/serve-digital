using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;

namespace ServeDigital.Application.BusinessRecords.Queries.CheckDuplicateBusinessName;

public sealed class CheckDuplicateBusinessNameHandler
{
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

        var normalized = query.LegalName.Trim().ToLower();

        return await _db.BusinessRecords
            .AsNoTracking()
            .Where(b => b.LegalName.ToLower() == normalized)
            .Select(b => new DuplicateBusinessRecordDto(
                b.Id,
                b.BusinessNumber,
                b.LegalName,
                b.BusinessType.ToString(),
                b.Status.ToString(),
                b.CreatedAtUtc))
            .ToListAsync(cancellationToken);
    }
}
