using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServeDigital.Application.Authorization;
using ServeDigital.Application.Reporting.Queries.ExportCaseReport;
using ServeDigital.Application.Reporting.Queries.GetCaseReport;
using ServeDigital.Domain.CaseManagement;
using System.Security.Claims;

namespace ServeDigital.Api.Controllers;

[ApiController]
[Route("api/v1/reports")]
[Authorize(Policy = Policies.CanViewReports)]
public class ReportsController : ControllerBase
{
    private readonly GetCaseReportHandler _caseReportHandler;
    private readonly ExportCaseReportHandler _exportCaseReportHandler;
    private readonly ILogger<ReportsController> _logger;

    public ReportsController(
        GetCaseReportHandler caseReportHandler,
        ExportCaseReportHandler exportCaseReportHandler,
        ILogger<ReportsController> logger)
    {
        _caseReportHandler = caseReportHandler;
        _exportCaseReportHandler = exportCaseReportHandler;
        _logger = logger;
    }

    /// <summary>Generates a filtered, paginated report of registration cases.</summary>
    [HttpGet("cases")]
    [ProducesResponseType(typeof(CaseReportResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCaseReport(
        [FromQuery] DateTime? fromDateUtc = null,
        [FromQuery] DateTime? toDateUtc = null,
        [FromQuery] string? status = null,
        [FromQuery] string? caseType = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        CaseStatus? statusFilter = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (Enum.TryParse<CaseStatus>(status, ignoreCase: true, out var parsedStatus))
                statusFilter = parsedStatus;
            else
                return BadRequest(new { error = $"Invalid case status '{status}'." });
        }

        CaseType? caseTypeFilter = null;
        if (!string.IsNullOrWhiteSpace(caseType))
        {
            if (Enum.TryParse<CaseType>(caseType, ignoreCase: true, out var parsedType))
                caseTypeFilter = parsedType;
            else
                return BadRequest(new { error = $"Invalid case type '{caseType}'." });
        }

        var query = new GetCaseReportQuery(fromDateUtc, toDateUtc, statusFilter, caseTypeFilter, page, pageSize);
        var result = await _caseReportHandler.HandleAsync(query, cancellationToken);
        return Ok(result);
    }

    /// <summary>Exports registration cases matching filters to a CSV file.</summary>
    [HttpGet("cases/export")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ExportCaseReport(
        [FromQuery] DateTime? fromDateUtc = null,
        [FromQuery] DateTime? toDateUtc = null,
        [FromQuery] string? status = null,
        [FromQuery] string? caseType = null,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        if (userId == Guid.Empty)
            return Unauthorized();

        CaseStatus? statusFilter = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (Enum.TryParse<CaseStatus>(status, ignoreCase: true, out var parsedStatus))
                statusFilter = parsedStatus;
            else
                return BadRequest(new { error = $"Invalid case status '{status}'." });
        }

        CaseType? caseTypeFilter = null;
        if (!string.IsNullOrWhiteSpace(caseType))
        {
            if (Enum.TryParse<CaseType>(caseType, ignoreCase: true, out var parsedType))
                caseTypeFilter = parsedType;
            else
                return BadRequest(new { error = $"Invalid case type '{caseType}'." });
        }

        var query = new ExportCaseReportQuery(userId, fromDateUtc, toDateUtc, statusFilter, caseTypeFilter);
        var result = await _exportCaseReportHandler.HandleAsync(query, cancellationToken);

        return File(result.Content, result.ContentType, result.FileName);
    }

    private Guid GetCurrentUserId()
    {
        var idStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(idStr, out var id) ? id : Guid.Empty;
    }
}
