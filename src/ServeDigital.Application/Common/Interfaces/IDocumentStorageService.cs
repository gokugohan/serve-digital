namespace ServeDigital.Application.Common.Interfaces;

/// <summary>
/// Result metadata from storing a binary file into protected storage.
/// </summary>
public sealed record StoredFileResult(
    string StoragePath,
    string Sha256Checksum,
    long FileSizeBytes);

/// <summary>
/// Abstraction for protected document storage.
/// Enforces Doc 05 FR-031 and Doc 06 §12.
/// </summary>
public interface IDocumentStorageService
{
    /// <summary>
    /// Validates and saves a file stream into protected storage, returning path, checksum, and size.
    /// </summary>
    Task<StoredFileResult> SaveAsync(
        Stream content,
        string originalFileName,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Opens a read stream for a stored file.
    /// </summary>
    Task<Stream> OpenReadAsync(
        string storagePath,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if a stored file exists.
    /// </summary>
    Task<bool> ExistsAsync(
        string storagePath,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a stored file if permitted.
    /// </summary>
    Task DeleteAsync(
        string storagePath,
        CancellationToken cancellationToken = default);
}
