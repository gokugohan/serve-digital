using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;

namespace ServeDigital.Application.Reporting.Queries.GetCaseReport;

public sealed class GetCaseReportHandler
{
    private readonly IApplicationDbContext _db;

    public GetCaseReportHandler(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<CaseReportResult> HandleAsync(
        GetCaseReportQuery query,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 500);

        var dbQuery = _db.RegistrationCases.AsNoTracking().AsQueryable();

        if (query.FromDateUtc.HasValue)
            dbQuery = dbQuery.Where(c => c.CreatedAtUtc >= query.FromDateUtc.Value);

        if (query.ToDateUtc.HasValue)
            dbQuery = dbQuery.Where(c => c.CreatedAtUtc <= query.ToDateUtc.Value);

        if (query.Status.HasValue)
            dbQuery = dbQuery.Where(c => c.Status == query.Status.Value);

        if (query.CaseType.HasValue)
            dbQuery = dbQuery.Where(c => c.CaseType == query.CaseType.Value);

        var totalCount = await dbQuery.CountAsync(cancellationToken);

        var items = await dbQuery
            .OrderByDescending(c => c.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new CaseReportItemDto(
                c.Id,
                c.CaseReference,
                c.CaseType.ToString(),
                c.Status.ToString(),
                c.LegalName,
                c.BusinessType.ToString(),
                c.ApplicantId,
                c.AssignedToUserId,
                c.CreatedAtUtc,
                c.SubmittedAtUtc,
                c.BusinessRecordId))
            .ToListAsync(cancellationToken);

        return new CaseReportResult(items, totalCount, page, pageSize);
    }
}
