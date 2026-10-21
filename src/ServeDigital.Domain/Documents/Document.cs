using ServeDigital.Domain.Common;

namespace ServeDigital.Domain.Documents;

/// <summary>
/// Aggregate root representing a logical document in the SERVE registry system.
/// Associated with a RegistrationCase, a BusinessRecord, or standalone.
/// Holds versioned binary attachments in <see cref="Versions"/>.
/// Enforces Doc 05 FR-030, FR-031, FR-032, FR-033.
/// </summary>
public class Document : AuditableEntity
{
    private readonly List<DocumentVersion> _versions = new();

    private Document() { } // EF Core

    /// <summary>
    /// Creates a new logical document.
    /// </summary>
    public static Document Create(
        string title,
        DocumentType documentType,
        Guid createdByUserId,
        Guid? caseId = null,
        Guid? businessRecordId = null,
        string? description = null)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Document title must not be empty.", nameof(title));

        if (title.Length > 200)
            throw new ArgumentException("Document title must not exceed 200 characters.", nameof(title));

        var now = DateTime.UtcNow;

        return new Document
        {
            Title = title.Trim(),
            DocumentType = documentType,
            CaseId = caseId,
            BusinessRecordId = businessRecordId,
            Description = description?.Trim(),
            CreatedAtUtc = now,
            CreatedByUserId = createdByUserId,
            UpdatedAtUtc = now,
            UpdatedByUserId = createdByUserId,
        };
    }

    /// <summary>The display title of the document.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>The classified document category.</summary>
    public DocumentType DocumentType { get; private set; }

    /// <summary>Optional descriptive details or notes about the document.</summary>
    public string? Description { get; private set; }

    /// <summary>Optional foreign key to the associated registration case.</summary>
    public Guid? CaseId { get; private set; }

    /// <summary>Optional foreign key to the associated business record.</summary>
    public Guid? BusinessRecordId { get; private set; }

    /// <summary>Immutable collection of all uploaded/generated binary versions.</summary>
    public IReadOnlyCollection<DocumentVersion> Versions => _versions.AsReadOnly();

    /// <summary>Returns the most recent version of the document, if any.</summary>
    public DocumentVersion? LatestVersion =>
        _versions.OrderByDescending(v => v.VersionNumber).FirstOrDefault();

    /// <summary>
    /// Appends a new binary version to this document.
    /// </summary>
    public DocumentVersion AddVersion(
        string fileName,
        string contentType,
        long fileSizeBytes,
        string storagePath,
        string sha256Checksum,
        Guid uploadedByUserId)
    {
        var nextVersionNumber = _versions.Count == 0 ? 1 : _versions.Max(v => v.VersionNumber) + 1;

        var version = new DocumentVersion(
            Id,
            nextVersionNumber,
            fileName,
            contentType,
            fileSizeBytes,
            storagePath,
            sha256Checksum,
            uploadedByUserId);

        _versions.Add(version);

        UpdatedAtUtc = DateTime.UtcNow;
        UpdatedByUserId = uploadedByUserId;

        return version;
    }
}
