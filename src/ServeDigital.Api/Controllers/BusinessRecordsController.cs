using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServeDigital.Application.Authorization;
using ServeDigital.Application.BusinessRecords.Commands.DeclareCommencement;
using ServeDigital.Application.BusinessRecords.Commands.SetTaxIdentificationNumber;
using ServeDigital.Application.BusinessRecords.Commands.ActivateBusinessRecord;
using ServeDigital.Application.BusinessRecords.Commands.CreateBusinessRecord;
using ServeDigital.Application.BusinessRecords.Commands.RevokeBusinessRecord;
using ServeDigital.Application.BusinessRecords.Commands.SuspendBusinessRecord;
using ServeDigital.Application.BusinessRecords.Commands.UpdateBusinessRecord;
using ServeDigital.Application.BusinessRecords.Queries.CheckDuplicateBusinessName;
using ServeDigital.Application.BusinessRecords.Queries.GetBusinessRecordById;
using ServeDigital.Application.BusinessRecords.Queries.GetBusinessRecords;
using ServeDigital.Domain.Registry;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

using ServeDigital.Application.BusinessRecords.Commands.AddBusinessActivity;
using ServeDigital.Application.BusinessRecords.Commands.AddBusinessRepresentative;
using ServeDigital.Application.BusinessRecords.Commands.RemoveBusinessActivity;
using ServeDigital.Application.BusinessRecords.Commands.RevokeBusinessRepresentative;
using ServeDigital.Application.BusinessRecords.Queries.GetBusinessActivities;
using ServeDigital.Application.BusinessRecords.Queries.GetBusinessRepresentatives;

namespace ServeDigital.Api.Controllers;

[ApiController]
[Route("api/v1/business-records")]
[Authorize] // All endpoints require authentication
public class BusinessRecordsController : ControllerBase
{
    private readonly CreateBusinessRecordHandler _createHandler;
    private readonly UpdateBusinessRecordHandler _updateHandler;
    private readonly ActivateBusinessRecordHandler _activateHandler;
    private readonly DeclareCommencementHandler _commencementHandler;
    private readonly SetTaxIdentificationNumberHandler _tinHandler;
    private readonly SuspendBusinessRecordHandler _suspendHandler;
    private readonly RevokeBusinessRecordHandler _revokeHandler;
    private readonly AddBusinessActivityHandler _addActivityHandler;
    private readonly RemoveBusinessActivityHandler _removeActivityHandler;
    private readonly GetBusinessActivitiesHandler _getActivitiesHandler;
    private readonly AddBusinessRepresentativeHandler _addRepHandler;
    private readonly RevokeBusinessRepresentativeHandler _revokeRepHandler;
    private readonly GetBusinessRepresentativesHandler _getRepsHandler;
    private readonly GetBusinessRecordsHandler _getHandler;
    private readonly GetBusinessRecordByIdHandler _getByIdHandler;
    private readonly CheckDuplicateBusinessNameHandler _checkDuplicateHandler;
    private readonly ILogger<BusinessRecordsController> _logger;

    public BusinessRecordsController(
        CreateBusinessRecordHandler createHandler,
        UpdateBusinessRecordHandler updateHandler,
        ActivateBusinessRecordHandler activateHandler,
        DeclareCommencementHandler commencementHandler,
        SetTaxIdentificationNumberHandler tinHandler,
        SuspendBusinessRecordHandler suspendHandler,
        RevokeBusinessRecordHandler revokeHandler,
        AddBusinessActivityHandler addActivityHandler,
        RemoveBusinessActivityHandler removeActivityHandler,
        GetBusinessActivitiesHandler getActivitiesHandler,
        AddBusinessRepresentativeHandler addRepHandler,
        RevokeBusinessRepresentativeHandler revokeRepHandler,
        GetBusinessRepresentativesHandler getRepsHandler,
        GetBusinessRecordsHandler getHandler,
        GetBusinessRecordByIdHandler getByIdHandler,
        CheckDuplicateBusinessNameHandler checkDuplicateHandler,
        ILogger<BusinessRecordsController> logger)
    {
        _createHandler = createHandler;
        _updateHandler = updateHandler;
        _activateHandler = activateHandler;
        _commencementHandler = commencementHandler;
        _tinHandler = tinHandler;
        _suspendHandler = suspendHandler;
        _revokeHandler = revokeHandler;
        _addActivityHandler = addActivityHandler;
        _removeActivityHandler = removeActivityHandler;
        _getActivitiesHandler = getActivitiesHandler;
        _addRepHandler = addRepHandler;
        _revokeRepHandler = revokeRepHandler;
        _getRepsHandler = getRepsHandler;
        _getHandler = getHandler;
        _getByIdHandler = getByIdHandler;
        _checkDuplicateHandler = checkDuplicateHandler;
        _logger = logger;
    }

    // ── GET /api/v1/business-records ──────────────────────────────────────────

    /// <summary>Returns a paginated list of business records with optional filters. Requires authentication.</summary>
    [HttpGet]
    [Authorize(Policy = Policies.CanViewBusinessRecords)]
    [ProducesResponseType(typeof(GetBusinessRecordsResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? status = null,
        [FromQuery] string? searchTerm = null,
        [FromQuery] string? businessNumber = null,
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

        var query = new GetBusinessRecordsQuery(statusFilter, page, pageSize, searchTerm, businessNumber);
        var result = await _getHandler.HandleAsync(query, cancellationToken);
        return Ok(result);
    }

    // ── GET /api/v1/business-records/check-duplicate ──────────────────────────

    /// <summary>Checks for duplicate business records by legal name.</summary>
    [HttpGet("check-duplicate")]
    [Authorize(Policy = Policies.CanViewBusinessRecords)]
    [ProducesResponseType(typeof(IReadOnlyList<DuplicateBusinessRecordDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> CheckDuplicate(
        [FromQuery] string? legalName = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _checkDuplicateHandler.HandleAsync(
            new CheckDuplicateBusinessNameQuery(legalName ?? string.Empty),
            cancellationToken);

        return Ok(result);
    }

    // ── GET /api/v1/business-records/{id} ─────────────────────────────────────

    /// <summary>Retrieves business record details by ID including history.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = Policies.CanViewBusinessRecords)]
    [ProducesResponseType(typeof(BusinessRecordDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var result = await _getByIdHandler.HandleAsync(
            new GetBusinessRecordByIdQuery(id),
            cancellationToken);

        if (result is null)
            return NotFound(new { error = $"Business record '{id}' was not found." });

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

        var userId = GetCurrentUserId();
        if (userId == Guid.Empty) return Unauthorized();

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
            nameof(GetById),
            new { id = newId },
            new CreateBusinessRecordResponse(newId));
    }

    // ── PUT /api/v1/business-records/{id} ─────────────────────────────────────

    /// <summary>Updates legal name and/or business type of a business record.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = Policies.CanManageBusinessRecords)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateBusinessRecordRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (!Enum.TryParse<BusinessType>(request.BusinessType, ignoreCase: true, out var businessType))
            return BadRequest(new { error = $"Invalid business type '{request.BusinessType}'." });

        var userId = GetCurrentUserId();
        if (userId == Guid.Empty) return Unauthorized();

        try
        {
            var command = new UpdateBusinessRecordCommand(id, request.LegalName, businessType, userId, request.Reason);
            await _updateHandler.HandleAsync(command, cancellationToken);
            return Ok(new { message = "Business record updated successfully." });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { error = $"Business record '{id}' was not found." });
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Update business record validation failure: {Message}", ex.Message);
            return BadRequest(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    // ── POST /api/v1/business-records/{id}/commencement ───────────────────────

    /// <summary>
    /// Records that the certificate was collected and the commencement declaration signed, listing the
    /// business's current activities, and activates the new business.
    /// </summary>
    [HttpPost("{id:guid}/commencement")]
    [Authorize(Policy = Policies.CanManageBusinessRecords)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeclareCommencement(
        Guid id,
        [FromBody] DeclareCommencementRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetCurrentUserId();
        if (userId == Guid.Empty) return Unauthorized();

        try
        {
            await _commencementHandler.HandleAsync(new DeclareCommencementCommand(id, request.SignedBy, userId), cancellationToken);
            return Ok(new { message = "Commencement declared; the business is active." });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    // ── PUT /api/v1/business-records/{id}/tin ─────────────────────────────────

    /// <summary>Records the Taxpayer Identification Number (TIN) issued by the tax authority (ATTL).</summary>
    [HttpPut("{id:guid}/tin")]
    [Authorize(Policy = Policies.CanManageBusinessRecords)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetTin(
        Guid id,
        [FromBody] SetTinRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            await _tinHandler.HandleAsync(new SetTaxIdentificationNumberCommand(id, request.Tin, GetCurrentUserId()), cancellationToken);
            return Ok(new { message = "TIN recorded." });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    // ── POST /api/v1/business-records/{id}/activate ───────────────────────────

    /// <summary>Reactivates a suspended business. New businesses are activated by declaring commencement.</summary>
    [HttpPost("{id:guid}/activate")]
    [Authorize(Policy = Policies.CanManageBusinessRecords)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Activate(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        if (userId == Guid.Empty) return Unauthorized();

        try
        {
            await _activateHandler.HandleAsync(new ActivateBusinessRecordCommand(id, userId), cancellationToken);
            return Ok(new { message = "Business record activated successfully." });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { error = $"Business record '{id}' was not found." });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    // ── POST /api/v1/business-records/{id}/suspend ────────────────────────────

    /// <summary>Suspends an active business record.</summary>
    [HttpPost("{id:guid}/suspend")]
    [Authorize(Policy = Policies.CanManageBusinessRecords)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Suspend(
        Guid id,
        [FromBody] SuspendBusinessRecordRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetCurrentUserId();
        if (userId == Guid.Empty) return Unauthorized();

        try
        {
            await _suspendHandler.HandleAsync(new SuspendBusinessRecordCommand(id, userId, request.Reason), cancellationToken);
            return Ok(new { message = "Business record suspended successfully." });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { error = $"Business record '{id}' was not found." });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    // ── POST /api/v1/business-records/{id}/revoke ─────────────────────────────

    /// <summary>Revokes an active or suspended business record.</summary>
    [HttpPost("{id:guid}/revoke")]
    [Authorize(Policy = Policies.CanManageBusinessRecords)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Revoke(
        Guid id,
        [FromBody] RevokeBusinessRecordRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetCurrentUserId();
        if (userId == Guid.Empty) return Unauthorized();

        try
        {
            await _revokeHandler.HandleAsync(new RevokeBusinessRecordCommand(id, userId, request.Reason), cancellationToken);
            return Ok(new { message = "Business record revoked successfully." });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { error = $"Business record '{id}' was not found." });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    // ── Activities ─────────────────────────────────────────────────────────────

    /// <summary>Lists economic activities associated with a business record.</summary>
    [HttpGet("{id:guid}/activities")]
    [Authorize(Policy = Policies.CanViewBusinessRecords)]
    [ProducesResponseType(typeof(IReadOnlyList<BusinessActivityDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetActivities(
        Guid id,
        [FromQuery] bool? onlyActive = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _getActivitiesHandler.HandleAsync(
                new GetBusinessActivitiesQuery(id, onlyActive),
                cancellationToken);

            return Ok(result);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { error = $"Business record '{id}' was not found." });
        }
    }

    /// <summary>Adds an economic activity to a business record.</summary>
    [HttpPost("{id:guid}/activities")]
    [Authorize(Policy = Policies.CanManageBusinessRecords)]
    [ProducesResponseType(typeof(AddBusinessActivityResult), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddActivity(
        Guid id,
        [FromBody] AddBusinessActivityRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetCurrentUserId();
        if (userId == Guid.Empty) return Unauthorized();

        try
        {
            var command = new AddBusinessActivityCommand(
                id,
                request.EconomicActivityId,
                request.IsPrimary,
                request.StartDate ?? DateTime.UtcNow.Date,
                userId);

            var result = await _addActivityHandler.HandleAsync(command, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>Ends/removes an economic activity from a business record.</summary>
    [HttpDelete("{id:guid}/activities/{activityId:guid}")]
    [Authorize(Policy = Policies.CanManageBusinessRecords)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveActivity(
        Guid id,
        Guid activityId,
        [FromQuery] DateTime? endDate = null,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        if (userId == Guid.Empty) return Unauthorized();

        try
        {
            var command = new RemoveBusinessActivityCommand(
                id,
                activityId,
                endDate ?? DateTime.UtcNow.Date,
                userId);

            await _removeActivityHandler.HandleAsync(command, cancellationToken);
            return Ok(new { message = "Business activity ended successfully." });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    // ── Representatives ────────────────────────────────────────────────────────

    /// <summary>Lists authorized representatives for a business record.</summary>
    [HttpGet("{id:guid}/representatives")]
    [Authorize(Policy = Policies.CanViewBusinessRecords)]
    [ProducesResponseType(typeof(IReadOnlyList<BusinessRepresentativeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRepresentatives(
        Guid id,
        [FromQuery] bool? onlyActive = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _getRepsHandler.HandleAsync(
                new GetBusinessRepresentativesQuery(id, onlyActive),
                cancellationToken);

            return Ok(result);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { error = $"Business record '{id}' was not found." });
        }
    }

    /// <summary>Adds an authorized representative to a business record.</summary>
    [HttpPost("{id:guid}/representatives")]
    [Authorize(Policy = Policies.CanManageBusinessRecords)]
    [ProducesResponseType(typeof(AddBusinessRepresentativeResult), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddRepresentative(
        Guid id,
        [FromBody] AddBusinessRepresentativeRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetCurrentUserId();
        if (userId == Guid.Empty) return Unauthorized();

        CivilStatus? civilStatus = null;
        if (request.CivilStatus is { } civilText)
        {
            if (!Enum.TryParse<CivilStatus>(civilText, ignoreCase: true, out var parsed))
                return BadRequest(new { error = $"Invalid civil status '{civilText}'." });
            civilStatus = parsed;
        }

        try
        {
            var command = new AddBusinessRepresentativeCommand(
                id,
                request.FullName,
                request.IdentificationNumber,
                request.Role,
                request.AppointedDate ?? DateTime.UtcNow.Date,
                request.Notes,
                userId,
                request.CapitalContribution,
                new RepresentativeParticulars(
                    request.IdentificationType,
                    request.Nationality,
                    civilStatus,
                    request.PersonalTaxIdentificationNumber,
                    request.PhoneNumber));

            var result = await _addRepHandler.HandleAsync(command, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, result);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { error = $"Business record '{id}' was not found." });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>Revokes an authorized representative.</summary>
    [HttpPost("{id:guid}/representatives/{repId:guid}/revoke")]
    [Authorize(Policy = Policies.CanManageBusinessRecords)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RevokeRepresentative(
        Guid id,
        Guid repId,
        [FromBody] RevokeBusinessRepresentativeRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        if (userId == Guid.Empty) return Unauthorized();

        try
        {
            var command = new RevokeBusinessRepresentativeCommand(
                id,
                repId,
                request?.RevokedDate ?? DateTime.UtcNow.Date,
                request?.Reason,
                userId);

            await _revokeRepHandler.HandleAsync(command, cancellationToken);
            return Ok(new { message = "Representative revoked successfully." });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    private Guid GetCurrentUserId()
    {
        var idStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(idStr, out var id) ? id : Guid.Empty;
    }
}

// ── Request / Response DTOs ───────────────────────────────────────────────────

public sealed record CreateBusinessRecordRequest(
    [Required][MaxLength(200)] string LegalName,
    [Required] string BusinessType);

public sealed record CreateBusinessRecordResponse(Guid Id);

public sealed record UpdateBusinessRecordRequest(
    [Required][MaxLength(200)] string LegalName,
    [Required] string BusinessType,
    [MaxLength(1000)] string? Reason);

public sealed record SuspendBusinessRecordRequest(
    [Required][MaxLength(1000)] string Reason);

public sealed record RevokeBusinessRecordRequest(
    [Required][MaxLength(1000)] string Reason);

public sealed record SetTinRequest([Required][MaxLength(30)] string Tin);

public sealed record DeclareCommencementRequest([Required][MaxLength(200)] string SignedBy);

public sealed record AddBusinessActivityRequest(
    [Required] Guid EconomicActivityId,
    bool IsPrimary = false,
    DateTime? StartDate = null);

public sealed record AddBusinessRepresentativeRequest(
    [Required][MaxLength(200)] string FullName,
    [Required][MaxLength(50)] string IdentificationNumber,
    [Required][MaxLength(100)] string Role,
    DateTime? AppointedDate = null,
    [MaxLength(1000)] string? Notes = null,
    [Range(0.01, 1_000_000_000)] decimal? CapitalContribution = null,
    [MaxLength(50)] string? IdentificationType = null,
    [MaxLength(100)] string? Nationality = null,
    string? CivilStatus = null,
    [MaxLength(50)] string? PersonalTaxIdentificationNumber = null,
    [MaxLength(50)] string? PhoneNumber = null);

public sealed record RevokeBusinessRepresentativeRequest(
    DateTime? RevokedDate = null,
    [MaxLength(1000)] string? Reason = null);
