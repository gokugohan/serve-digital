namespace ServeDigital.Application.Common.Interfaces;

/// <summary>
/// Result of a generated document template.
/// </summary>
public sealed record GeneratedDocumentResult(
    string FileName,
    string ContentType,
    byte[] Content);

/// <summary>
/// Service for generating approved document templates and receipts.
/// Enforces Doc 05 FR-034, FR-035 and Doc 07 §12.
/// All outputs carry non-official disclaimers until institutional validation.
/// </summary>
public interface IDocumentGeneratorService
{
    Task<GeneratedDocumentResult> GenerateCaseSummaryAsync(
        Guid caseId,
        CancellationToken cancellationToken = default);
}
