using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;

namespace ServeDigital.Application.BusinessRecords.Queries.GetBusinessRepresentatives;

public sealed class GetBusinessRepresentativesHandler
{
    private readonly IApplicationDbContext _db;

    public GetBusinessRepresentativesHandler(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<BusinessRepresentativeDto>> HandleAsync(
        GetBusinessRepresentativesQuery query,
        CancellationToken cancellationToken = default)
    {
        var exists = await _db.BusinessRecords.AnyAsync(r => r.Id == query.BusinessRecordId, cancellationToken);
        if (!exists)
            throw new KeyNotFoundException($"Business record '{query.BusinessRecordId}' was not found.");

        var q = _db.BusinessRepresentatives.Where(r => r.BusinessRecordId == query.BusinessRecordId);

        if (query.OnlyActive.HasValue && query.OnlyActive.Value)
        {
            q = q.Where(r => r.IsActive);
        }

        var list = await q.OrderByDescending(r => r.IsActive)
            .ThenBy(r => r.FullName)
            .ToListAsync(cancellationToken);

        return list.Select(r => new BusinessRepresentativeDto(
            r.Id,
            r.BusinessRecordId,
            r.FullName,
            r.IdentificationNumber,
            r.Role,
            r.IsActive,
            r.AppointedDate,
            r.RevokedDate,
            r.Notes,
            r.CapitalContribution,
            r.IdentificationType,
            r.Nationality,
            r.CivilStatus?.ToString(),
            r.PersonalTaxIdentificationNumber,
            r.PhoneNumber)).ToList();
    }
}
