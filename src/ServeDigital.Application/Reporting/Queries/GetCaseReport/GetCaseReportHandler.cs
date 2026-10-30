using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.CaseManagement;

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

        var rows = await dbQuery
            .OrderByDescending(c => c.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new { Case = c, DecidedAtUtc = c.Decisions.Max(d => (DateTime?)d.DecidedAtUtc) })
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;
        var items = rows.Select(r => new CaseReportItemDto(
                r.Case.Id,
                r.Case.CaseReference,
                r.Case.CaseType.ToString(),
                r.Case.Status.ToString(),
                r.Case.LegalName,
                r.Case.BusinessType.ToString(),
                r.Case.ApplicantId,
                r.Case.AssignedToUserId,
                r.Case.CreatedAtUtc,
                r.Case.SubmittedAtUtc,
                r.Case.BusinessRecordId,
                r.Case.CollectionDueAtUtc,
                r.DecidedAtUtc,
                RegistrationCase.DeadlineState(r.Case.Status, r.Case.CollectionDueAtUtc, r.DecidedAtUtc, now)))
            .ToList();

        return new CaseReportResult(items, totalCount, page, pageSize);
    }
}
