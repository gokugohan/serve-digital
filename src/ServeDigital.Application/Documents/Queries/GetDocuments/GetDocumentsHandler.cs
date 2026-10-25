using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;

namespace ServeDigital.Application.Documents.Queries.GetDocuments;

public sealed class GetDocumentsHandler
{
    private readonly IApplicationDbContext _db;

    public GetDocumentsHandler(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<GetDocumentsResult> HandleAsync(
        GetDocumentsQuery query,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var dbQuery = _db.Documents.AsNoTracking().Include(d => d.Versions).AsQueryable();

        if (query.CaseId.HasValue)
            dbQuery = dbQuery.Where(d => d.CaseId == query.CaseId.Value);

        if (query.BusinessRecordId.HasValue)
            dbQuery = dbQuery.Where(d => d.BusinessRecordId == query.BusinessRecordId.Value);

        if (query.DocumentType.HasValue)
            dbQuery = dbQuery.Where(d => d.DocumentType == query.DocumentType.Value);

        var totalCount = await dbQuery.CountAsync(cancellationToken);

        var items = await dbQuery
            .OrderByDescending(d => d.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(d => new DocumentSummaryDto(
                d.Id,
                d.Title,
                d.DocumentType.ToString(),
                d.Description,
                d.CaseId,
                d.BusinessRecordId,
                d.Versions.OrderByDescending(v => v.VersionNumber).Select(v => v.VersionNumber).FirstOrDefault(),
                d.Versions.OrderByDescending(v => v.VersionNumber).Select(v => v.FileName).FirstOrDefault(),
                d.Versions.OrderByDescending(v => v.VersionNumber).Select(v => (long?)v.FileSizeBytes).FirstOrDefault(),
                d.Versions.OrderByDescending(v => v.VersionNumber).Select(v => v.Sha256Checksum).FirstOrDefault(),
                d.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new GetDocumentsResult(items, totalCount, page, pageSize);
    }
}
