using ServeDigital.Domain.Common;

namespace ServeDigital.Domain.Documents;

/// <summary>
/// Immutable record of a specific binary version of a <see cref="Document"/>.
/// Tracks physical storage coordinates, checksum, file size, and upload attribution.
/// Enforces Doc 05 FR-031, FR-033 and Doc 06 §12.
/// </summary>
public sealed class DocumentVersion : Entity
{
    public Guid DocumentId { get; private set; }
    public int VersionNumber { get; private set; }
    public string FileName { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public long FileSizeBytes { get; private set; }
    public string StoragePath { get; private set; } = string.Empty;
    public string Sha256Checksum { get; private set; } = string.Empty;
    public DateTime UploadedAtUtc { get; private set; }
    public Guid UploadedByUserId { get; private set; }

    private DocumentVersion() { } // EF Core

    public DocumentVersion(
        Guid documentId,
        int versionNumber,
        string fileName,
        string contentType,
        long fileSizeBytes,
        string storagePath,
        string sha256Checksum,
        Guid uploadedByUserId,
        DateTime? uploadedAtUtc = null)
    {
        if (versionNumber < 1)
            throw new ArgumentOutOfRangeException(nameof(versionNumber), "Version number must be at least 1.");

        if (string.IsNullOrWhiteSpace(fileName))
            throw new ArgumentException("Filename must not be empty.", nameof(fileName));

        if (string.IsNullOrWhiteSpace(contentType))
            throw new ArgumentException("Content type must not be empty.", nameof(contentType));

        if (fileSizeBytes < 0)
            throw new ArgumentOutOfRangeException(nameof(fileSizeBytes), "File size must not be negative.");

        if (string.IsNullOrWhiteSpace(storagePath))
            throw new ArgumentException("Storage path must not be empty.", nameof(storagePath));

        if (string.IsNullOrWhiteSpace(sha256Checksum))
            throw new ArgumentException("SHA256 checksum must not be empty.", nameof(sha256Checksum));

        Id = Guid.NewGuid();
        DocumentId = documentId;
        VersionNumber = versionNumber;
        FileName = fileName.Trim();
        ContentType = contentType.Trim();
        FileSizeBytes = fileSizeBytes;
        StoragePath = storagePath.Trim();
        Sha256Checksum = sha256Checksum.Trim();
        UploadedByUserId = uploadedByUserId;
        UploadedAtUtc = uploadedAtUtc ?? DateTime.UtcNow;
    }
}
