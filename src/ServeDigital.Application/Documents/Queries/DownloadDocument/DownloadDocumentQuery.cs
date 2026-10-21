namespace ServeDigital.Application.Documents.Queries.DownloadDocument;

public sealed record DownloadDocumentQuery(Guid DocumentId, int? VersionNumber = null);

public sealed record DownloadDocumentResult(
    Stream Stream,
    string FileName,
    string ContentType);
