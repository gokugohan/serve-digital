using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.Documents;

namespace ServeDigital.Application.Documents.Commands.GenerateProvisionalCertificate;

public sealed class GenerateProvisionalCertificateHandler
{
    private readonly IApplicationDbContext _db;
    private readonly IDocumentGeneratorService _generator;
    private readonly IDocumentStorageService _storage;
    private readonly IAuditService _audit;

    public GenerateProvisionalCertificateHandler(
        IApplicationDbContext db,
        IDocumentGeneratorService generator,
        IDocumentStorageService storage,
        IAuditService audit)
    {
        _db = db;
        _generator = generator;
        _storage = storage;
        _audit = audit;
    }

    public async Task<GenerateProvisionalCertificateResult> HandleAsync(
        GenerateProvisionalCertificateCommand command,
        CancellationToken cancellationToken = default)
    {
        var registrationCase = await _db.RegistrationCases
            .FirstOrDefaultAsync(c => c.Id == command.CaseId, cancellationToken)
            ?? throw new KeyNotFoundException($"Registration case '{command.CaseId}' was not found.");

        // Generate the provisional summary document
        var generated = await _generator.GenerateCaseSummaryAsync(command.CaseId, cancellationToken);

        // Store into protected document storage
        using var stream = new MemoryStream(generated.Content);
        var stored = await _storage.SaveAsync(stream, generated.FileName, cancellationToken);

        // Create logical Document
        var title = $"Provisional Case Summary — {registrationCase.CaseReference}";
        var document = Document.Create(
            title,
            DocumentType.ProvisionalRegistrationCertificate,
            command.ActorUserId,
            caseId: registrationCase.Id,
            businessRecordId: registrationCase.BusinessRecordId,
            description: "System-generated provisional case summary (Non-official evaluation copy).");

        var version = document.AddVersion(
            generated.FileName,
            generated.ContentType,
            stored.FileSizeBytes,
            stored.StoragePath,
            stored.Sha256Checksum,
            command.ActorUserId);

        await _db.Documents.AddAsync(document, cancellationToken);

        await _audit.RecordAsync(
            actionType: "Document.Generated",
            targetEntityType: "Document",
            targetEntityId: document.Id.ToString(),
            actorUserId: command.ActorUserId,
            detail: $"Provisional summary document generated for Case '{registrationCase.CaseReference}'.",
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        return new GenerateProvisionalCertificateResult(
            document.Id,
            version.Id,
            version.FileName,
            version.FileSizeBytes);
    }
}
