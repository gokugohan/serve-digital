using ServeDigital.Domain.Documents;

namespace ServeDigital.Application.Documents.Commands.UploadDocument;

public sealed record UploadDocumentCommand(
    string Title,
    DocumentType DocumentType,
    string FileName,
    string ContentType,
    Stream Content,
    Guid ActorUserId,
    Guid? CaseId = null,
    Guid? BusinessRecordId = null,
    string? Description = null);

public sealed record UploadDocumentResult(
    Guid DocumentId,
    Guid VersionId,
    int VersionNumber,
    string FileName,
    long FileSizeBytes,
    string Sha256Checksum);
