using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;

namespace ServeDigital.Application.Cases.Queries.GetCases;

public sealed class GetCasesHandler
{
    private readonly IApplicationDbContext _db;

    public GetCasesHandler(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<GetCasesResult> HandleAsync(
        GetCasesQuery query,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var dbQuery = _db.RegistrationCases.AsNoTracking();

        if (query.Status.HasValue)
            dbQuery = dbQuery.Where(c => c.Status == query.Status.Value);

        if (query.ApplicantId.HasValue)
            dbQuery = dbQuery.Where(c => c.ApplicantId == query.ApplicantId.Value);

        if (query.AssignedToUserId.HasValue)
            dbQuery = dbQuery.Where(c => c.AssignedToUserId == query.AssignedToUserId.Value);

        var totalCount = await dbQuery.CountAsync(cancellationToken);

        var items = await dbQuery
            .OrderByDescending(c => c.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new CaseSummaryDto(
                c.Id,
                c.CaseReference,
                c.CaseType.ToString(),
                c.Status.ToString(),
                c.LegalName,
                c.BusinessType.ToString(),
                c.ApplicantId,
                c.AssignedToUserId,
                c.BusinessRecordId,
                c.CreatedAtUtc,
                c.SubmittedAtUtc))
            .ToListAsync(cancellationToken);

        return new GetCasesResult(items, totalCount, page, pageSize);
    }
}
