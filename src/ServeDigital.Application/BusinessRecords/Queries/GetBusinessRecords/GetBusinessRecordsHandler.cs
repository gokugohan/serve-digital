using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;

namespace ServeDigital.Application.BusinessRecords.Queries.GetBusinessRecords;

/// <summary>
/// Handles <see cref="GetBusinessRecordsQuery"/>.
/// Returns a paginated, projected list of business records.
/// Domain entities are not exposed directly — summary DTOs are returned instead.
/// </summary>
public sealed class GetBusinessRecordsHandler
{
    private readonly IApplicationDbContext _db;

    public GetBusinessRecordsHandler(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<GetBusinessRecordsResult> HandleAsync(
        GetBusinessRecordsQuery query,
        CancellationToken cancellationToken = default)
    {
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var page = Math.Max(1, query.Page);

        var dbQuery = _db.BusinessRecords.AsNoTracking();

        if (query.Status.HasValue)
            dbQuery = dbQuery.Where(b => b.Status == query.Status.Value);

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var term = query.SearchTerm.Trim().ToLower();
            dbQuery = dbQuery.Where(b => b.LegalName.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(query.BusinessNumber))
        {
            var bn = query.BusinessNumber.Trim();
            dbQuery = dbQuery.Where(b => b.BusinessNumber == bn);
        }

        var totalCount = await dbQuery.CountAsync(cancellationToken);

        var items = await dbQuery
            .OrderByDescending(b => b.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(b => new BusinessRecordSummary(
                b.Id,
                b.BusinessNumber,
                b.LegalName,
                b.BusinessType.ToString(),
                b.Status.ToString(),
                b.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new GetBusinessRecordsResult(items, totalCount, page, pageSize);
    }
}
