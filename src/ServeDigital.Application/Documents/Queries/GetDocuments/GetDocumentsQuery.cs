using ServeDigital.Domain.Documents;

namespace ServeDigital.Application.Documents.Queries.GetDocuments;

public sealed record GetDocumentsQuery(
    Guid? CaseId = null,
    Guid? BusinessRecordId = null,
    DocumentType? DocumentType = null,
    int Page = 1,
    int PageSize = 25);

public sealed record DocumentSummaryDto(
    Guid Id,
    string Title,
    string DocumentType,
    string? Description,
    Guid? CaseId,
    Guid? BusinessRecordId,
    int LatestVersionNumber,
    string? LatestFileName,
    long? LatestFileSizeBytes,
    string? LatestSha256Checksum,
    DateTime CreatedAtUtc);

public sealed record GetDocumentsResult(
    IReadOnlyList<DocumentSummaryDto> Items,
    int TotalCount,
    int Page,
    int PageSize);
