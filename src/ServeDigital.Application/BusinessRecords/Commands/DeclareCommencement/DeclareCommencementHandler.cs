using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;

namespace ServeDigital.Application.BusinessRecords.Commands.DeclareCommencement;

/// <summary>
/// The applicant collects the registration certificate and signs the declaration of commencement of
/// economic activity at a SERVE office; the business then becomes active.
/// </summary>
public sealed record DeclareCommencementCommand(Guid BusinessRecordId, string SignedBy, Guid ActorUserId);

public sealed class DeclareCommencementHandler
{
    private readonly IApplicationDbContext _db;
    private readonly IAuditService _audit;

    public DeclareCommencementHandler(IApplicationDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task HandleAsync(DeclareCommencementCommand command, CancellationToken cancellationToken = default)
    {
        var record = await _db.BusinessRecords
            .Include(r => r.Activities)
            .Include(r => r.History)
            .FirstOrDefaultAsync(r => r.Id == command.BusinessRecordId, cancellationToken)
            ?? throw new KeyNotFoundException($"Business record '{command.BusinessRecordId}' was not found.");

        record.DeclareCommencement(command.SignedBy, command.ActorUserId);

        await _audit.RecordAsync(
            actionType: "BusinessRecord.CommencementDeclared",
            targetEntityType: "BusinessRecord",
            targetEntityId: record.Id.ToString(),
            actorUserId: command.ActorUserId,
            detail: $"Certificate {record.BusinessNumber} collected and commencement declared by {record.CommencementDeclaredBy}; business activated.",
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
    }
}
