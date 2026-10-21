using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;

namespace ServeDigital.Application.Documents.Queries.GetDocumentById;

public sealed class GetDocumentByIdHandler
{
    private readonly IApplicationDbContext _db;

    public GetDocumentByIdHandler(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<DocumentDetailDto?> HandleAsync(
        GetDocumentByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        var doc = await _db.Documents
            .AsNoTracking()
            .Include(d => d.Versions)
            .FirstOrDefaultAsync(d => d.Id == query.Id, cancellationToken);

        if (doc is null)
            return null;

        var versions = doc.Versions
            .OrderByDescending(v => v.VersionNumber)
            .Select(v => new DocumentVersionDto(
                v.Id,
                v.VersionNumber,
                v.FileName,
                v.ContentType,
                v.FileSizeBytes,
                v.Sha256Checksum,
                v.UploadedAtUtc,
                v.UploadedByUserId))
            .ToList();

        return new DocumentDetailDto(
            doc.Id,
            doc.Title,
            doc.DocumentType.ToString(),
            doc.Description,
            doc.CaseId,
            doc.BusinessRecordId,
            doc.CreatedAtUtc,
            doc.CreatedByUserId,
            doc.UpdatedAtUtc,
            doc.UpdatedByUserId,
            versions);
    }
}
