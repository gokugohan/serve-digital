using ServeDigital.Application.Cases;
using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;

namespace ServeDigital.Application.BusinessRecords.Queries.GetBusinessRecordById;

public sealed class GetBusinessRecordByIdHandler
{
    private readonly IApplicationDbContext _db;

    public GetBusinessRecordByIdHandler(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<BusinessRecordDetailDto?> HandleAsync(
        GetBusinessRecordByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        var record = await _db.BusinessRecords
            .AsNoTracking()
            .Include(r => r.History)
            .FirstOrDefaultAsync(r => r.Id == query.Id, cancellationToken);

        if (record is null)
            return null;

        var historyDtos = record.History
            .OrderByDescending(h => h.ChangedAtUtc)
            .Select(h => new BusinessRecordHistoryDto(
                h.Id,
                h.BusinessRecordId,
                h.FieldName,
                h.OldValue,
                h.NewValue,
                h.ChangedByUserId,
                h.ChangedAtUtc,
                h.ChangeReason))
            .ToList();

        return new BusinessRecordDetailDto(
            record.Id,
            record.BusinessNumber,
            record.LegalName,
            record.BusinessType.ToString(),
            record.Status.ToString(),
            record.CreatedAtUtc,
            record.UpdatedAtUtc,
            record.CreatedByUserId,
            record.UpdatedByUserId,
            historyDtos,
            record.ExpirationDateUtc,
            record.LastRenewedAtUtc,
            record.RegisteredAddress.ToDto(),
            record.CommencementDeclaredAtUtc,
            record.CommencementDeclaredBy,
            record.ShareCapital,
            record.TaxIdentificationNumber,
            record.Origin?.ToString(),
            record.ContactPhone,
            record.ContactEmail,
            await DirectEditRules.ActivitiesAllowedAsync(_db, record, cancellationToken),
            await DirectEditRules.PeopleAllowedAsync(_db, record, cancellationToken));
    }
}
