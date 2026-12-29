using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Application.Settings;
using ServeDigital.Domain.Documents;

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
    private readonly ProcessSettingsService _settings;

    public DeclareCommencementHandler(IApplicationDbContext db, IAuditService audit, ProcessSettingsService settings)
    {
        _db = db;
        _audit = audit;
        _settings = settings;
    }

    public async Task HandleAsync(DeclareCommencementCommand command, CancellationToken cancellationToken = default)
    {
        var record = await _db.BusinessRecords
            .Include(r => r.Activities)
            .Include(r => r.History)
            .FirstOrDefaultAsync(r => r.Id == command.BusinessRecordId, cancellationToken)
            ?? throw new KeyNotFoundException($"Business record '{command.BusinessRecordId}' was not found.");

        if ((await _settings.GetAsync(cancellationToken)).RequireCertificateBeforeActivation &&
            !await _db.Documents.AnyAsync(
                d => d.BusinessRecordId == record.Id && d.DocumentType == DocumentType.RegistrationCertificate, cancellationToken))
            throw new InvalidOperationException(
                "Issue the registration certificate first: the applicant collects it when signing the declaration.");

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
