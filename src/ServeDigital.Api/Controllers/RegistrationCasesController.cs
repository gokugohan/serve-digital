using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServeDigital.Application.Authorization;
using ServeDigital.Application.Cases.Commands.AssignCase;
using ServeDigital.Application.Cases.Commands.CreateCase;
using ServeDigital.Application.Cases.Commands.RecordDecision;
using ServeDigital.Application.Cases.Commands.RecordReview;
using ServeDigital.Application.Cases.Commands.RequestCorrection;
using ServeDigital.Application.Cases.Commands.ReviewCompleteness;
using ServeDigital.Application.Cases.Commands.SubmitCase;
using ServeDigital.Application.Cases.Queries.GetCaseById;
using ServeDigital.Application.Cases.Queries.GetCases;
using ServeDigital.Domain.CaseManagement;
using ServeDigital.Domain.Registry;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

using ServeDigital.Application.Cases.Commands.CreateAmendmentCase;
using ServeDigital.Application.Cases.Commands.CreateRenewalCase;

namespace ServeDigital.Api.Controllers;

[ApiController]
[Route("api/v1/registration-cases")]
[Authorize]
public class RegistrationCasesController : ControllerBase
{
    private readonly CreateCaseHandler _createHandler;
    private readonly CreateAmendmentCaseHandler _amendmentHandler;
    private readonly CreateRenewalCaseHandler _renewalHandler;
    private readonly SubmitCaseHandler _submitHandler;
    private readonly AssignCaseHandler _assignHandler;
    private readonly ReviewCompletenessHandler _completenessHandler;
    private readonly RequestCorrectionHandler _correctionHandler;
    private readonly RecordReviewHandler _reviewHandler;
    private readonly RecordDecisionHandler _decisionHandler;
    private readonly GetCasesHandler _getCasesHandler;
    private readonly GetCaseByIdHandler _getCaseByIdHandler;
    private readonly ILogger<RegistrationCasesController> _logger;

    public RegistrationCasesController(
        CreateCaseHandler createHandler,
        CreateAmendmentCaseHandler amendmentHandler,
        CreateRenewalCaseHandler renewalHandler,
        SubmitCaseHandler submitHandler,
        AssignCaseHandler assignHandler,
        ReviewCompletenessHandler completenessHandler,
        RequestCorrectionHandler correctionHandler,
        RecordReviewHandler reviewHandler,
        RecordDecisionHandler decisionHandler,
        GetCasesHandler getCasesHandler,
        GetCaseByIdHandler getCaseByIdHandler,
        ILogger<RegistrationCasesController> logger)
    {
        _createHandler = createHandler;
        _amendmentHandler = amendmentHandler;
        _renewalHandler = renewalHandler;
        _submitHandler = submitHandler;
        _assignHandler = assignHandler;
        _completenessHandler = completenessHandler;
        _correctionHandler = correctionHandler;
        _reviewHandler = reviewHandler;
        _decisionHandler = decisionHandler;
        _getCasesHandler = getCasesHandler;
        _getCaseByIdHandler = getCaseByIdHandler;
        _logger = logger;
    }

    // ── POST /api/v1/registration-cases ────────────────────────────────────────

    /// <summary>Creates a new registration case in Draft status.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(CreateCaseResult), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Create(
        [FromBody] CreateRegistrationCaseRequest request,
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
            var command = new CreateCaseCommand(request.LegalName, businessType, userId);
            var result = await _createHandler.HandleAsync(command, cancellationToken);

            return CreatedAtAction(
                nameof(GetById),
                new { id = result.Id },
                result);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Create case validation error: {Message}", ex.Message);
            return BadRequest(new { error = ex.Message });
        }
    }

    // ── POST /api/v1/registration-cases/amendments ─────────────────────────────

    /// <summary>Creates a new amendment case for an active or suspended business.</summary>
    [HttpPost("amendments")]
    [ProducesResponseType(typeof(CreateCaseResult), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateAmendment(
        [FromBody] CreateAmendmentCaseRequest request,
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
            var command = new CreateAmendmentCaseCommand(
                request.BusinessRecordId,
                request.LegalName,
                businessType,
                userId,
                request.ChangeReason);

            var result = await _amendmentHandler.HandleAsync(command, cancellationToken);

            return CreatedAtAction(
                nameof(GetById),
                new { id = result.Id },
                result);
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

    // ── POST /api/v1/registration-cases/renewals ───────────────────────────────

    /// <summary>Creates a new renewal case for an active or suspended business.</summary>
    [HttpPost("renewals")]
    [ProducesResponseType(typeof(CreateCaseResult), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateRenewal(
        [FromBody] CreateRenewalCaseRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetCurrentUserId();
        if (userId == Guid.Empty) return Unauthorized();

        try
        {
            var command = new CreateRenewalCaseCommand(
                request.BusinessRecordId,
                userId,
                request.Notes);

            var result = await _renewalHandler.HandleAsync(command, cancellationToken);

            return CreatedAtAction(
                nameof(GetById),
                new { id = result.Id },
                result);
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

    // ── GET /api/v1/registration-cases ─────────────────────────────────────────

    /// <summary>Lists registration cases matching filters.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(GetCasesResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? status = null,
        [FromQuery] Guid? applicantId = null,
        [FromQuery] Guid? assignedToUserId = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken cancellationToken = default)
    {
        CaseStatus? statusFilter = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<CaseStatus>(status, ignoreCase: true, out var parsed))
                return BadRequest(new { error = $"Invalid status value '{status}'." });
            statusFilter = parsed;
        }

        // If user is solely an Applicant, restrict to their own cases
        var userId = GetCurrentUserId();
        if (User.IsInRole("Applicant") && !User.IsInRole("Administrator") && !User.IsInRole("RegistrationOfficer") && !User.IsInRole("Supervisor"))
        {
            applicantId = userId;
        }

        var query = new GetCasesQuery(statusFilter, applicantId, assignedToUserId, page, pageSize);
        var result = await _getCasesHandler.HandleAsync(query, cancellationToken);
        return Ok(result);
    }

    // ── GET /api/v1/registration-cases/{id} ────────────────────────────────────

    /// <summary>Retrieves registration case details by ID.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(CaseDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var caseDetail = await _getCaseByIdHandler.HandleAsync(new GetCaseByIdQuery(id), cancellationToken);
        if (caseDetail is null)
            return NotFound(new { error = $"Registration case '{id}' was not found." });

        var userId = GetCurrentUserId();
        if (User.IsInRole("Applicant") && !User.IsInRole("Administrator") && !User.IsInRole("RegistrationOfficer") && !User.IsInRole("Supervisor"))
        {
            if (caseDetail.ApplicantId != userId)
                return Forbid();
        }

        return Ok(caseDetail);
    }

    // ── POST /api/v1/registration-cases/{id}/submit ───────────────────────────

    /// <summary>Submits a draft or returned case for formal processing.</summary>
    [HttpPost("{id:guid}/submit")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Submit(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        if (userId == Guid.Empty) return Unauthorized();

        try
        {
            await _submitHandler.HandleAsync(new SubmitCaseCommand(id, userId), cancellationToken);
            return Ok(new { message = "Case submitted successfully." });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { error = $"Registration case '{id}' was not found." });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    // ── POST /api/v1/registration-cases/{id}/assignments ──────────────────────

    /// <summary>Assigns or reassigns a case to an officer.</summary>
    [HttpPost("{id:guid}/assignments")]
    [Authorize(Policy = Policies.CanAssignCases)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Assign(
        Guid id,
        [FromBody] AssignCaseRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var assignedBy = GetCurrentUserId();

        try
        {
            await _assignHandler.HandleAsync(
                new AssignCaseCommand(id, request.OfficerUserId, assignedBy, request.Notes),
                cancellationToken);

            return Ok(new { message = "Case assigned successfully." });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { error = $"Registration case '{id}' was not found." });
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

    // ── POST /api/v1/registration-cases/{id}/completeness-review ──────────────

    /// <summary>Records the result of an intake completeness review.</summary>
    [HttpPost("{id:guid}/completeness-review")]
    [Authorize(Policy = Policies.CanManageCases)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CompletenessReview(
        Guid id,
        [FromBody] RecordCompletenessRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (!Enum.TryParse<CompletenessOutcome>(request.Outcome, ignoreCase: true, out var outcome))
            return BadRequest(new { error = $"Invalid completeness outcome '{request.Outcome}'." });

        var officerUserId = GetCurrentUserId();

        try
        {
            await _completenessHandler.HandleAsync(
                new ReviewCompletenessCommand(id, outcome, officerUserId, request.Notes),
                cancellationToken);

            return Ok(new { message = "Completeness review recorded successfully." });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { error = $"Registration case '{id}' was not found." });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    // ── POST /api/v1/registration-cases/{id}/correction-requests ──────────────

    /// <summary>Issues a formal deficiency / correction request to the applicant.</summary>
    [HttpPost("{id:guid}/correction-requests")]
    [Authorize(Policy = Policies.CanManageCases)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RequestCorrection(
        Guid id,
        [FromBody] RequestCorrectionRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var officerUserId = GetCurrentUserId();

        try
        {
            var items = request.Items.Select(i => new Application.Cases.Commands.RequestCorrection.CorrectionItemInput(
                i.FieldOrDocument, i.Description)).ToList();

            await _correctionHandler.HandleAsync(
                new RequestCorrectionCommand(id, request.Instructions, items, officerUserId),
                cancellationToken);

            return Ok(new { message = "Correction request issued successfully." });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { error = $"Registration case '{id}' was not found." });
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

    // ── POST /api/v1/registration-cases/{id}/reviews ───────────────────────────

    /// <summary>Records substantive examination findings and recommendation.</summary>
    [HttpPost("{id:guid}/reviews")]
    [Authorize(Policy = Policies.CanManageCases)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RecordReview(
        Guid id,
        [FromBody] RecordReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var officerUserId = GetCurrentUserId();

        try
        {
            await _reviewHandler.HandleAsync(
                new RecordReviewCommand(id, request.Findings, request.Recommendation, officerUserId),
                cancellationToken);

            return Ok(new { message = "Review recorded successfully." });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { error = $"Registration case '{id}' was not found." });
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

    // ── POST /api/v1/registration-cases/{id}/decisions ────────────────────────

    /// <summary>Records an authorized administrative decision (Approved or Rejected).</summary>
    [HttpPost("{id:guid}/decisions")]
    [Authorize(Policy = Policies.CanRecordDecisions)]
    [ProducesResponseType(typeof(RecordDecisionResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RecordDecision(
        Guid id,
        [FromBody] RecordDecisionRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (!Enum.TryParse<DecisionOutcome>(request.Outcome, ignoreCase: true, out var outcome))
            return BadRequest(new { error = $"Invalid decision outcome '{request.Outcome}'." });

        var decisionMakerUserId = GetCurrentUserId();

        try
        {
            var result = await _decisionHandler.HandleAsync(
                new RecordDecisionCommand(id, outcome, request.Reasons, decisionMakerUserId),
                cancellationToken);

            return Ok(result);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { error = $"Registration case '{id}' was not found." });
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

// ── Request DTOs ─────────────────────────────────────────────────────────────

public sealed record CreateRegistrationCaseRequest(
    [Required][MaxLength(200)] string LegalName,
    [Required] string BusinessType);

public sealed record CreateAmendmentCaseRequest(
    [Required] Guid BusinessRecordId,
    [Required][MaxLength(200)] string LegalName,
    [Required] string BusinessType,
    [Required][MaxLength(2000)] string ChangeReason);

public sealed record CreateRenewalCaseRequest(
    [Required] Guid BusinessRecordId,
    [MaxLength(1000)] string? Notes);

public sealed record AssignCaseRequest(
    [Required] Guid OfficerUserId,
    [MaxLength(1000)] string? Notes);

public sealed record RecordCompletenessRequest(
    [Required] string Outcome,
    [MaxLength(1000)] string? Notes);

public sealed record CorrectionItemRequestDto(
    [Required][MaxLength(200)] string FieldOrDocument,
    [Required][MaxLength(1000)] string Description);

public sealed record RequestCorrectionRequest(
    [Required][MaxLength(2000)] string Instructions,
    [Required] List<CorrectionItemRequestDto> Items);

public sealed record RecordReviewRequest(
    [Required][MaxLength(4000)] string Findings,
    [MaxLength(1000)] string? Recommendation);

public sealed record RecordDecisionRequest(
    [Required] string Outcome,
    [Required][MaxLength(2000)] string Reasons);
