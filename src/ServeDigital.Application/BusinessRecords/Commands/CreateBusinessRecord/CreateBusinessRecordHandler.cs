using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.BusinessRecords.Commands.CreateBusinessRecord;

/// <summary>
/// Handles <see cref="CreateBusinessRecordCommand"/>.
/// Creates the business record and writes an audit event atomically.
/// </summary>
public sealed class CreateBusinessRecordHandler
{
    private readonly IApplicationDbContext _db;
    private readonly IAuditService _audit;

    public CreateBusinessRecordHandler(IApplicationDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task<Guid> HandleAsync(
        CreateBusinessRecordCommand command,
        CancellationToken cancellationToken = default)
    {
        // Domain factory — validates LegalName and sets initial status
        var businessRecord = BusinessRecord.Create(
            command.LegalName,
            command.BusinessType,
            command.CreatedByUserId);

        await _db.BusinessRecords.AddAsync(businessRecord, cancellationToken);

        // Stage audit event in the same unit of work
        await _audit.RecordAsync(
            actionType: "BusinessRecord.Created",
            targetEntityType: "BusinessRecord",
            targetEntityId: businessRecord.Id.ToString(),
            actorUserId: command.CreatedByUserId,
            detail: $"LegalName={businessRecord.LegalName}; Type={businessRecord.BusinessType}",
            cancellationToken: cancellationToken);

        // Single SaveChanges — BusinessRecord + AuditEvent committed atomically
        await _db.SaveChangesAsync(cancellationToken);

        return businessRecord.Id;
    }
}
