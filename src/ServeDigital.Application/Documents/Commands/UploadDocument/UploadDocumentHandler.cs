using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.Documents;

namespace ServeDigital.Application.Documents.Commands.UploadDocument;

public sealed class UploadDocumentHandler
{
    private readonly IApplicationDbContext _db;
    private readonly IDocumentStorageService _storage;
    private readonly IAuditService _audit;

    public UploadDocumentHandler(
        IApplicationDbContext db,
        IDocumentStorageService storage,
        IAuditService audit)
    {
        _db = db;
        _storage = storage;
        _audit = audit;
    }

    public async Task<UploadDocumentResult> HandleAsync(
        UploadDocumentCommand command,
        CancellationToken cancellationToken = default)
    {
        if (command.CaseId.HasValue)
        {
            var caseExists = await _db.RegistrationCases
                .AnyAsync(c => c.Id == command.CaseId.Value, cancellationToken);
            if (!caseExists)
                throw new KeyNotFoundException($"Registration case '{command.CaseId.Value}' was not found.");
        }

        if (command.BusinessRecordId.HasValue)
        {
            var recordExists = await _db.BusinessRecords
                .AnyAsync(b => b.Id == command.BusinessRecordId.Value, cancellationToken);
            if (!recordExists)
                throw new KeyNotFoundException($"Business record '{command.BusinessRecordId.Value}' was not found.");
        }

        // Save physical file via protected storage
        var stored = await _storage.SaveAsync(command.Content, command.FileName, cancellationToken);

        // Create logical Document
        var document = Document.Create(
            command.Title,
            command.DocumentType,
            command.ActorUserId,
            command.CaseId,
            command.BusinessRecordId,
            command.Description);

        // Add initial Version
        var version = document.AddVersion(
            command.FileName,
            command.ContentType,
            stored.FileSizeBytes,
            stored.StoragePath,
            stored.Sha256Checksum,
            command.ActorUserId);

        await _db.Documents.AddAsync(document, cancellationToken);

        // Record AuditEvent
        await _audit.RecordAsync(
            actionType: "Document.Uploaded",
            targetEntityType: "Document",
            targetEntityId: document.Id.ToString(),
            actorUserId: command.ActorUserId,
            detail: $"Document '{document.Title}' (Type={document.DocumentType}, Version=1, Size={stored.FileSizeBytes} bytes) uploaded.",
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        return new UploadDocumentResult(
            document.Id,
            version.Id,
            version.VersionNumber,
            version.FileName,
            version.FileSizeBytes,
            version.Sha256Checksum);
    }
}
