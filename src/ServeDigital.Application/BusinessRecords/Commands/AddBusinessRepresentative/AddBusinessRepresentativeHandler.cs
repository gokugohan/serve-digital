using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;

namespace ServeDigital.Application.BusinessRecords.Commands.AddBusinessRepresentative;

public sealed class AddBusinessRepresentativeHandler
{
    private readonly IApplicationDbContext _db;
    private readonly IAuditService _audit;

    public AddBusinessRepresentativeHandler(IApplicationDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task<AddBusinessRepresentativeResult> HandleAsync(
        AddBusinessRepresentativeCommand command,
        CancellationToken cancellationToken = default)
    {
        var record = await _db.BusinessRecords
            .Include(r => r.Representatives)
            .Include(r => r.History)
            .FirstOrDefaultAsync(r => r.Id == command.BusinessRecordId, cancellationToken)
            ?? throw new KeyNotFoundException($"Business record '{command.BusinessRecordId}' was not found.");

        await DirectEditRules.EnsurePeopleAsync(_db, record, cancellationToken);
        var rep = record.AddRepresentative(
            command.FullName,
            command.IdentificationNumber,
            command.Role,
            command.AppointedDate,
            command.Notes,
            command.ActorUserId,
            command.CapitalContribution,
            command.Particulars);

        _db.BusinessRepresentatives.Add(rep);

        await _audit.RecordAsync(
            actionType: "BusinessRepresentative.Added",
            targetEntityType: "BusinessRecord",
            targetEntityId: record.Id.ToString(),
            actorUserId: command.ActorUserId,
            detail: $"Representative '{rep.FullName}' ({rep.Role}) added.",
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        return new AddBusinessRepresentativeResult(
            rep.Id,
            rep.BusinessRecordId,
            rep.FullName,
            rep.IdentificationNumber,
            rep.Role,
            rep.IsActive,
            rep.AppointedDate,
            rep.RevokedDate,
            rep.Notes,
            rep.CapitalContribution,
            rep.IdentificationType,
            rep.Nationality,
            rep.CivilStatus?.ToString(),
            rep.PersonalTaxIdentificationNumber,
            rep.PhoneNumber);
    }
}
