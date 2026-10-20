using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServeDigital.Application.Authorization;
using ServeDigital.Application.BusinessRecords.Commands.CreateBusinessRecord;
using ServeDigital.Application.BusinessRecords.Queries.GetBusinessRecords;
using ServeDigital.Domain.Registry;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace ServeDigital.Api.Controllers;

[ApiController]
[Route("api/v1/business-records")]
[Authorize] // All endpoints require authentication
public class BusinessRecordsController : ControllerBase
{
    private readonly CreateBusinessRecordHandler _createHandler;
    private readonly GetBusinessRecordsHandler _getHandler;
    private readonly ILogger<BusinessRecordsController> _logger;

    public BusinessRecordsController(
        CreateBusinessRecordHandler createHandler,
        GetBusinessRecordsHandler getHandler,
        ILogger<BusinessRecordsController> logger)
    {
        _createHandler = createHandler;
        _getHandler = getHandler;
        _logger = logger;
    }

    // ── GET /api/v1/business-records ──────────────────────────────────────────

    /// <summary>Returns a paginated list of business records. Requires authentication.</summary>
    [HttpGet]
    [Authorize(Policy = Policies.CanViewBusinessRecords)]
    [ProducesResponseType(typeof(GetBusinessRecordsResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken cancellationToken = default)
    {
        BusinessStatus? statusFilter = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<BusinessStatus>(status, ignoreCase: true, out var parsed))
                return BadRequest(new { error = $"Invalid status value '{status}'." });
            statusFilter = parsed;
        }

        var query = new GetBusinessRecordsQuery(statusFilter, page, pageSize);
        var result = await _getHandler.HandleAsync(query, cancellationToken);
        return Ok(result);
    }

    // ── POST /api/v1/business-records ─────────────────────────────────────────

    /// <summary>
    /// Creates a new business record in Draft status.
    /// Requires the CanManageBusinessRecords policy (Administrator or RegistrationOfficer).
    /// </summary>
    [HttpPost]
    [Authorize(Policy = Policies.CanManageBusinessRecords)]
    [ProducesResponseType(typeof(CreateBusinessRecordResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create(
        [FromBody] CreateBusinessRecordRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (!Enum.TryParse<BusinessType>(request.BusinessType, ignoreCase: true, out var businessType))
            return BadRequest(new { error = $"Invalid business type '{request.BusinessType}'." });

        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdStr, out var userId))
            return Unauthorized();

        Guid newId;
        try
        {
            var command = new CreateBusinessRecordCommand(request.LegalName, businessType, userId);
            newId = await _createHandler.HandleAsync(command, cancellationToken);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Create business record validation failure: {Message}", ex.Message);
            return BadRequest(new { error = ex.Message });
        }

        return CreatedAtAction(
            nameof(GetAll),
            new { id = newId },
            new CreateBusinessRecordResponse(newId));
    }
}

// ── Request / Response DTOs ───────────────────────────────────────────────────

public sealed record CreateBusinessRecordRequest(
    [Required][MaxLength(200)] string LegalName,
    [Required] string BusinessType);

public sealed record CreateBusinessRecordResponse(Guid Id);
