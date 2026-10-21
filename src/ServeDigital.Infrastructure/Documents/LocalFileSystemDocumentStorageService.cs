using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using ServeDigital.Application.Common.Interfaces;
using System.Security.Cryptography;

namespace ServeDigital.Infrastructure.Documents;

/// <summary>
/// Protected file system document storage implementation.
/// Enforces Doc 05 FR-031 and Doc 06 §12 (type validation, max size, checksumming, non-public directory).
/// </summary>
public sealed class LocalFileSystemDocumentStorageService : IDocumentStorageService
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".png", ".jpg", ".jpeg", ".docx", ".txt", ".csv"
    };

    public const long MaxFileSizeBytes = 10 * 1024 * 1024; // 10 MB limit

    private readonly string _storageRoot;
    private readonly ILogger<LocalFileSystemDocumentStorageService> _logger;

    public LocalFileSystemDocumentStorageService(
        IConfiguration configuration,
        ILogger<LocalFileSystemDocumentStorageService> logger)
    {
        _logger = logger;
        var configPath = configuration["Storage:DocumentPath"];
        _storageRoot = !string.IsNullOrWhiteSpace(configPath)
            ? configPath
            : Path.Combine(AppContext.BaseDirectory, "App_Data", "Documents");

        if (!Directory.Exists(_storageRoot))
        {
            Directory.CreateDirectory(_storageRoot);
            _logger.LogInformation("Created document storage directory at {Path}", _storageRoot);
        }
    }

    public async Task<StoredFileResult> SaveAsync(
        Stream content,
        string originalFileName,
        CancellationToken cancellationToken = default)
    {
        if (content is null)
            throw new ArgumentNullException(nameof(content));

        if (string.IsNullOrWhiteSpace(originalFileName))
            throw new ArgumentException("Original filename must not be empty.", nameof(originalFileName));

        var ext = Path.GetExtension(originalFileName);
        if (string.IsNullOrWhiteSpace(ext) || !AllowedExtensions.Contains(ext))
            throw new ArgumentException($"File extension '{ext}' is not permitted.", nameof(originalFileName));

        var sanitizedFileName = Path.GetFileName(originalFileName);
        var uniqueFileName = $"{Guid.NewGuid():N}_{sanitizedFileName}";
        var fullPath = Path.Combine(_storageRoot, uniqueFileName);

        using var sha256 = SHA256.Create();
        long totalBytes = 0;

        await using (var fileStream = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            var buffer = new byte[81920]; // 80 KB buffer
            int read;
            while ((read = await content.ReadAsync(buffer, 0, buffer.Length, cancellationToken)) > 0)
            {
                totalBytes += read;
                if (totalBytes > MaxFileSizeBytes)
                {
                    fileStream.Close();
                    File.Delete(fullPath);
                    throw new ArgumentException($"File exceeds maximum permitted size of {MaxFileSizeBytes} bytes.");
                }

                await fileStream.WriteAsync(buffer, 0, read, cancellationToken);
                sha256.TransformBlock(buffer, 0, read, null, 0);
            }

            sha256.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
        }

        var hashHex = Convert.ToHexString(sha256.Hash ?? Array.Empty<byte>()).ToLowerInvariant();

        return new StoredFileResult(uniqueFileName, hashHex, totalBytes);
    }

    public Task<Stream> OpenReadAsync(
        string storagePath,
        CancellationToken cancellationToken = default)
    {
        var fullPath = ResolveFullPath(storagePath);
        if (!File.Exists(fullPath))
            throw new FileNotFoundException($"Stored document '{storagePath}' was not found.", fullPath);

        Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        return Task.FromResult(stream);
    }

    public Task<bool> ExistsAsync(
        string storagePath,
        CancellationToken cancellationToken = default)
    {
        var fullPath = ResolveFullPath(storagePath);
        return Task.FromResult(File.Exists(fullPath));
    }

    public Task DeleteAsync(
        string storagePath,
        CancellationToken cancellationToken = default)
    {
        var fullPath = ResolveFullPath(storagePath);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }

        return Task.CompletedTask;
    }

    private string ResolveFullPath(string storagePath)
    {
        var sanitized = Path.GetFileName(storagePath);
        return Path.Combine(_storageRoot, sanitized);
    }
}
