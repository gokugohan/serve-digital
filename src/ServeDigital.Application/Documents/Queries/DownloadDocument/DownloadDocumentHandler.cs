using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;

namespace ServeDigital.Application.Documents.Queries.DownloadDocument;

public sealed class DownloadDocumentHandler
{
    private readonly IApplicationDbContext _db;
    private readonly IDocumentStorageService _storage;

    public DownloadDocumentHandler(IApplicationDbContext db, IDocumentStorageService storage)
    {
        _db = db;
        _storage = storage;
    }

    public async Task<DownloadDocumentResult> HandleAsync(
        DownloadDocumentQuery query,
        CancellationToken cancellationToken = default)
    {
        var doc = await _db.Documents
            .AsNoTracking()
            .Include(d => d.Versions)
            .FirstOrDefaultAsync(d => d.Id == query.DocumentId, cancellationToken)
            ?? throw new KeyNotFoundException($"Document '{query.DocumentId}' was not found.");

        var version = query.VersionNumber.HasValue
            ? doc.Versions.FirstOrDefault(v => v.VersionNumber == query.VersionNumber.Value)
            : doc.LatestVersion;

        if (version is null)
            throw new KeyNotFoundException($"Requested version for document '{query.DocumentId}' was not found.");

        var stream = await _storage.OpenReadAsync(version.StoragePath, cancellationToken);

        return new DownloadDocumentResult(stream, version.FileName, version.ContentType);
    }
}
