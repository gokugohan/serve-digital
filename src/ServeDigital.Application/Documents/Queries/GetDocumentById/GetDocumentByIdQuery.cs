namespace ServeDigital.Application.Documents.Queries.GetDocumentById;

public sealed record GetDocumentByIdQuery(Guid Id);

public sealed record DocumentVersionDto(
    Guid Id,
    int VersionNumber,
    string FileName,
    string ContentType,
    long FileSizeBytes,
    string Sha256Checksum,
    DateTime UploadedAtUtc,
    Guid UploadedByUserId);

public sealed record DocumentDetailDto(
    Guid Id,
    string Title,
    string DocumentType,
    string? Description,
    Guid? CaseId,
    Guid? BusinessRecordId,
    DateTime CreatedAtUtc,
    Guid? CreatedByUserId,
    DateTime UpdatedAtUtc,
    Guid? UpdatedByUserId,
    IReadOnlyList<DocumentVersionDto> Versions);
