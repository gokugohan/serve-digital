using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.CaseManagement;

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

        var now = DateTime.UtcNow;
        var withServe = RegistrationCase.WithServeStatuses;
        var dbQuery = _db.RegistrationCases.AsNoTracking();

        if (query.OverdueOnly)
            dbQuery = dbQuery.Where(c => c.CollectionDueAtUtc < now && withServe.Contains(c.Status));

        if (query.Statuses is { Count: > 0 })
            dbQuery = dbQuery.Where(c => query.Statuses.Contains(c.Status));

        // Matches the case reference or the business's legal name
        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var term = query.SearchTerm.Trim().ToLower();
            dbQuery = dbQuery.Where(c =>
                c.CaseReference.ToLower().Contains(term) || c.LegalName.ToLower().Contains(term));
        }

        if (query.ApplicantId.HasValue)
            dbQuery = dbQuery.Where(c => c.ApplicantId == query.ApplicantId.Value);

        if (query.AssignedToUserId.HasValue)
            dbQuery = dbQuery.Where(c => c.AssignedToUserId == query.AssignedToUserId.Value);

        var totalCount = await dbQuery.CountAsync(cancellationToken);

        // Overdue work is shown most overdue first
        var ordered = query.OverdueOnly
            ? dbQuery.OrderBy(c => c.CollectionDueAtUtc)
            : dbQuery.OrderByDescending(c => c.CreatedAtUtc);

        var rows = await ordered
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
                c.SubmittedAtUtc,
                c.CollectionDueAtUtc,
                null))
            .ToListAsync(cancellationToken);

        // Decision dates are not loaded here, so decided applications show no deadline state in lists
        var items = rows
            .Select(r => r with
            {
                DeadlineState = RegistrationCase.DeadlineState(Enum.Parse<CaseStatus>(r.Status), r.DueAtUtc, null, now),
            })
            .ToList();

        return new GetCasesResult(items, totalCount, page, pageSize);
    }
}
