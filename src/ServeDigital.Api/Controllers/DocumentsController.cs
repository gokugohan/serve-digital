using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServeDigital.Api.Security;
using ServeDigital.Application.Authorization;
using ServeDigital.Application.Documents.Commands.GenerateProvisionalCertificate;
using ServeDigital.Application.Documents.Commands.UploadDocument;
using ServeDigital.Application.Documents.Queries.DownloadDocument;
using ServeDigital.Application.Documents.Queries.GetDocumentById;
using ServeDigital.Application.Documents.Queries.GetDocuments;
using ServeDigital.Domain.Documents;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace ServeDigital.Api.Controllers;

[ApiController]
[Route("api/v1/documents")]
[Authorize]
public class DocumentsController : ControllerBase
{
    private readonly UploadDocumentHandler _uploadHandler;
    private readonly GetDocumentByIdHandler _getByIdHandler;
    private readonly GetDocumentsHandler _getDocumentsHandler;
    private readonly DownloadDocumentHandler _downloadHandler;
    private readonly GenerateProvisionalCertificateHandler _generateProvisionalHandler;
    private readonly ApplicantAccess _applicantAccess;
    private readonly ILogger<DocumentsController> _logger;

    public DocumentsController(
        UploadDocumentHandler uploadHandler,
        GetDocumentByIdHandler getByIdHandler,
        GetDocumentsHandler getDocumentsHandler,
        DownloadDocumentHandler downloadHandler,
        GenerateProvisionalCertificateHandler generateProvisionalHandler,
        ApplicantAccess applicantAccess,
        ILogger<DocumentsController> logger)
    {
        _applicantAccess = applicantAccess;
        _uploadHandler = uploadHandler;
        _getByIdHandler = getByIdHandler;
        _getDocumentsHandler = getDocumentsHandler;
        _downloadHandler = downloadHandler;
        _generateProvisionalHandler = generateProvisionalHandler;
        _logger = logger;
    }

    // ── POST /api/v1/documents ──────────────────────────────────────────────────

    /// <summary>
    /// Uploads a new document or document version. Staff may attach to any case or business;
    /// applicants only to their own case while it is a draft or returned for correction.
    /// </summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(UploadDocumentResult), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Upload(
        [FromForm] UploadDocumentRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (request.File is null || request.File.Length == 0)
            return BadRequest(new { error = "No file was provided for upload." });

        if (!Enum.TryParse<DocumentType>(request.DocumentType, ignoreCase: true, out var docType))
            return BadRequest(new { error = $"Invalid document type '{request.DocumentType}'." });

        var userId = GetCurrentUserId();
        if (userId == Guid.Empty)
            return Unauthorized();

        if (!User.IsStaff())
        {
            if (request.CaseId is null || request.BusinessRecordId is not null)
                return BadRequest(new { error = "Attach the document to one of your applications." });

            if (!await _applicantAccess.OwnsCaseAsync(request.CaseId.Value, userId, cancellationToken))
                return Forbid();

            if (!await _applicantAccess.CanEditCaseAsync(request.CaseId.Value, userId, cancellationToken))
                return BadRequest(new { error = "Documents can only be added while the application is a draft or returned for correction." });

            if (docType == DocumentType.ProvisionalRegistrationCertificate)
                return BadRequest(new { error = "Certificates are issued by SERVE and cannot be uploaded." });
        }

        try
        {
            await using var stream = request.File.OpenReadStream();
            var command = new UploadDocumentCommand(
                request.Title,
                docType,
                request.File.FileName,
                ContentTypeFor(request.File.FileName),
                stream,
                userId,
                request.CaseId,
                request.BusinessRecordId,
                request.Description);

            var result = await _uploadHandler.HandleAsync(command, cancellationToken);

            return CreatedAtAction(
                nameof(GetById),
                new { id = result.DocumentId },
                result);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Upload document validation error: {Message}", ex.Message);
            return BadRequest(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Upload document invalid operation: {Message}", ex.Message);
            return BadRequest(new { error = ex.Message });
        }
    }

    // ── GET /api/v1/documents ───────────────────────────────────────────────────

    /// <summary>Lists documents matching optional filters. Applicants must filter by one of their own cases.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(GetDocumentsResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetDocuments(
        [FromQuery] Guid? caseId = null,
        [FromQuery] Guid? businessRecordId = null,
        [FromQuery] string? documentType = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken cancellationToken = default)
    {
        if (!User.IsStaff())
        {
            if (caseId is null || businessRecordId is not null ||
                !await _applicantAccess.OwnsCaseAsync(caseId.Value, GetCurrentUserId(), cancellationToken))
                return Forbid();
        }

        DocumentType? typeFilter = null;
        if (!string.IsNullOrWhiteSpace(documentType))
        {
            if (Enum.TryParse<DocumentType>(documentType, ignoreCase: true, out var parsed))
                typeFilter = parsed;
            else
                return BadRequest(new { error = $"Invalid document type '{documentType}'." });
        }

        var query = new GetDocumentsQuery(caseId, businessRecordId, typeFilter, page, pageSize);
        var result = await _getDocumentsHandler.HandleAsync(query, cancellationToken);
        return Ok(result);
    }

    // ── GET /api/v1/documents/{id} ──────────────────────────────────────────────

    /// <summary>Gets a document's details and versions by ID.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(DocumentDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        if (!User.IsStaff() && !await _applicantAccess.CanViewDocumentAsync(id, GetCurrentUserId(), cancellationToken))
            return NotFound(new { error = $"Document with ID '{id}' was not found." });

        var result = await _getByIdHandler.HandleAsync(new GetDocumentByIdQuery(id), cancellationToken);
        if (result is null)
            return NotFound(new { error = $"Document with ID '{id}' was not found." });

        return Ok(result);
    }

    // ── GET /api/v1/documents/{id}/download ─────────────────────────────────────

    /// <summary>Downloads a document file stream.</summary>
    [HttpGet("{id:guid}/download")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Download(
        Guid id,
        [FromQuery] int? versionNumber = null,
        CancellationToken cancellationToken = default)
    {
        if (!User.IsStaff() && !await _applicantAccess.CanViewDocumentAsync(id, GetCurrentUserId(), cancellationToken))
            return NotFound(new { error = $"Document with ID '{id}' was not found." });

        try
        {
            var result = await _downloadHandler.HandleAsync(
                new DownloadDocumentQuery(id, versionNumber),
                cancellationToken);

            return File(result.Stream, result.ContentType, result.FileName);
        }
        catch (FileNotFoundException ex)
        {
            _logger.LogWarning("Document file not found: {Message}", ex.Message);
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Document not found: {Message}", ex.Message);
            return NotFound(new { error = ex.Message });
        }
    }

    // ── POST /api/v1/documents/cases/{caseId}/generate-provisional ──────────────

    /// <summary>Generates a non-official provisional case summary document.</summary>
    [HttpPost("cases/{caseId:guid}/generate-provisional")]
    [Authorize(Policy = Policies.CanManageCases)]
    [ProducesResponseType(typeof(GenerateProvisionalCertificateResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GenerateProvisional(
        Guid caseId,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        if (userId == Guid.Empty)
            return Unauthorized();

        try
        {
            var result = await _generateProvisionalHandler.HandleAsync(
                new GenerateProvisionalCertificateCommand(caseId, userId),
                cancellationToken);

            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Generate provisional document error: {Message}", ex.Message);
            return BadRequest(new { error = ex.Message });
        }
    }

    // ── Helper ──────────────────────────────────────────────────────────────────

    /// <summary>
    /// Content type derived from the (allowlisted) extension, never from the uploading client,
    /// so a file cannot be stored and served as a different type than its extension implies.
    /// </summary>
    private static string ContentTypeFor(string fileName) =>
        Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf",
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".txt" => "text/plain",
            ".csv" => "text/csv",
            _ => "application/octet-stream",
        };

    private Guid GetCurrentUserId()
    {
        var idStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(idStr, out var id) ? id : Guid.Empty;
    }
}

// ── Request DTOs ─────────────────────────────────────────────────────────────────

public sealed record UploadDocumentRequest(
    [Required][MaxLength(200)] string Title,
    [Required] string DocumentType,
    [Required] IFormFile File,
    Guid? CaseId,
    Guid? BusinessRecordId,
    [MaxLength(1000)] string? Description);
