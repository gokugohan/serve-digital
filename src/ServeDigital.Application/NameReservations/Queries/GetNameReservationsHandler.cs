using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.NameReservations.Queries;

/// <summary>
/// Lists name requests. <c>RequestedByUserId</c> restricts the list to one requester (applicants see
/// only their own). <c>State</c> filters by Pending, Valid, InUse, Used, Expired or Rejected.
/// </summary>
public sealed record GetNameReservationsQuery(
    string? State = null,
    string? SearchTerm = null,
    Guid? RequestedByUserId = null,
    int Page = 1,
    int PageSize = 20);

public sealed record GetNameReservationsResult(
    IReadOnlyList<NameReservationDto> Items,
    int TotalCount,
    int Page,
    int PageSize);

public sealed class GetNameReservationsHandler
{
    private readonly IApplicationDbContext _db;

    public GetNameReservationsHandler(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<GetNameReservationsResult> HandleAsync(
        GetNameReservationsQuery query,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var q = _db.NameReservations.AsNoTracking();

        if (query.RequestedByUserId is { } requester)
            q = q.Where(r => r.RequestedByUserId == requester);

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var term = query.SearchTerm.Trim().ToLower();
            q = q.Where(r => r.Name.ToLower().Contains(term) ||
                             (r.CertificateNumber != null && r.CertificateNumber.ToLower().Contains(term)));
        }

        q = query.State switch
        {
            "Pending" => q.Where(r => r.Status == NameReservationStatus.Pending),
            "Rejected" => q.Where(r => r.Status == NameReservationStatus.Rejected),
            "Used" => q.Where(r => r.ConsumedAtUtc != null),
            "Expired" => q.Where(r => r.Status == NameReservationStatus.Approved && r.ConsumedAtUtc == null && r.ExpiresAtUtc <= now),
            "InUse" => q.Where(r => r.Status == NameReservationStatus.Approved && r.ConsumedAtUtc == null && r.ExpiresAtUtc > now && r.CaseId != null),
            "Valid" => q.Where(r => r.Status == NameReservationStatus.Approved && r.ConsumedAtUtc == null && r.ExpiresAtUtc > now && r.CaseId == null),
            _ => q,
        };

        var total = await q.CountAsync(cancellationToken);
        var rows = await q
            .OrderByDescending(r => r.Status == NameReservationStatus.Pending)
            .ThenByDescending(r => r.RequestedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new GetNameReservationsResult(rows.Select(r => r.ToDto(now)).ToList(), total, page, pageSize);
    }
}
