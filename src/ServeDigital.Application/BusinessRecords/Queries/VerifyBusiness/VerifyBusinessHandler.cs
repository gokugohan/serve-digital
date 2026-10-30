using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.BusinessRecords.Queries.VerifyBusiness;

/// <summary>Public check that a business number (NUE) belongs to a registered business, and its standing.</summary>
public sealed record VerifyBusinessQuery(string BusinessNumber);

/// <summary>
/// What anyone may see about a registered business: no addresses, owners or contact details.
/// <c>Status</c> is the register status (e.g. Active, Suspended, Revoked).
/// </summary>
public sealed record PublicBusinessDto(
    string BusinessNumber,
    string LegalName,
    string BusinessType,
    string Status,
    DateTime RegisteredAtUtc,
    DateTime? ActiveSinceUtc,
    DateTime? ExpiresAtUtc,
    IReadOnlyList<PublicActivityDto> Activities);

public sealed record PublicActivityDto(string Code, string Description, bool IsPrimary);

public sealed class VerifyBusinessHandler
{
    private readonly IApplicationDbContext _db;

    public VerifyBusinessHandler(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<PublicBusinessDto?> HandleAsync(VerifyBusinessQuery query, CancellationToken cancellationToken = default)
    {
        var number = query.BusinessNumber.Trim().ToUpperInvariant();
        var record = await _db.BusinessRecords
            .AsNoTracking()
            .Include(r => r.Activities)
            .FirstOrDefaultAsync(r => r.BusinessNumber == number, cancellationToken);

        // A business still being set up is not yet on the public register
        if (record is null || record.Status is BusinessStatus.Draft or BusinessStatus.UnderReview)
            return null;

        return new PublicBusinessDto(
            record.BusinessNumber!,
            record.LegalName,
            record.BusinessType.ToString(),
            record.Status.ToString(),
            record.CreatedAtUtc,
            record.CommencementDeclaredAtUtc,
            record.ExpirationDateUtc,
            record.Activities
                .Where(a => a.IsActive)
                .OrderByDescending(a => a.IsPrimary)
                .Select(a => new PublicActivityDto(a.ActivityCode, a.Description, a.IsPrimary))
                .ToList());
    }
}
