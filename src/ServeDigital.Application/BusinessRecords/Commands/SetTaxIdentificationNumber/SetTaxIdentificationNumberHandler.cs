using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;

namespace ServeDigital.Application.BusinessRecords.Commands.SetTaxIdentificationNumber;

/// <summary>Records the TIN the tax authority (ATTL) issued to a registered business.</summary>
public sealed record SetTaxIdentificationNumberCommand(Guid BusinessRecordId, string Tin, Guid ActorUserId);

public sealed class SetTaxIdentificationNumberHandler
{
    private readonly IApplicationDbContext _db;
    private readonly IAuditService _audit;

    public SetTaxIdentificationNumberHandler(IApplicationDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task HandleAsync(SetTaxIdentificationNumberCommand command, CancellationToken cancellationToken = default)
    {
        var record = await _db.BusinessRecords
            .Include(r => r.History)
            .FirstOrDefaultAsync(r => r.Id == command.BusinessRecordId, cancellationToken)
            ?? throw new KeyNotFoundException($"Business record '{command.BusinessRecordId}' was not found.");

        var tin = command.Tin.Trim().ToUpperInvariant();
        var taken = await _db.BusinessRecords.AnyAsync(
            r => r.Id != record.Id && r.TaxIdentificationNumber == tin, cancellationToken);
        if (taken)
            throw new InvalidOperationException($"TIN {tin} is already recorded for another business.");

        record.SetTaxIdentificationNumber(tin, command.ActorUserId);

        await _audit.RecordAsync(
            actionType: "BusinessRecord.TinRecorded",
            targetEntityType: "BusinessRecord",
            targetEntityId: record.Id.ToString(),
            actorUserId: command.ActorUserId,
            detail: $"TIN {record.TaxIdentificationNumber} recorded for {record.BusinessNumber}.",
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
    }
}
