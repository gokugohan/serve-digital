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
using ServeDigital.Application.Cases;
using ServeDigital.Application.Cases.Commands.CaptureApplication;
using ServeDigital.Application.Cases.Commands.UpdateDraft;
using ServeDigital.Api.Security;
using ServeDigital.Application.Cases.Queries.GetCaseById;
using ServeDigital.Application.Cases.Queries.GetCases;
using ServeDigital.Application.Cases.Queries.GetDocumentChecklist;
using ServeDigital.Domain.CaseManagement;
using ServeDigital.Domain.Registry;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

using ServeDigital.Application.Cases.Commands.CreateAmendmentCase;
using ServeDigital.Application.Cases.Commands.CreateRenewalCase;
using ServeDigital.Application.Cases.Commands.CreateActivityAdditionCase;
using ServeDigital.Application.Cases.Commands.CreateRegisterChangeCase;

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
    private readonly CreateRegisterChangeCaseHandler _registerChangeHandler;
    private readonly GetCasesHandler _getCasesHandler;
    private readonly GetCaseByIdHandler _getCaseByIdHandler;
    private readonly UpdateDraftHandler _updateDraftHandler;
    private readonly CaptureApplicationHandler _captureHandler;
    private readonly CreateActivityAdditionCaseHandler _activityAdditionHandler;
    private readonly GetDocumentChecklistHandler _checklistHandler;
    private readonly ApplicantAccess _applicantAccess;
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
        UpdateDraftHandler updateDraftHandler,
        CaptureApplicationHandler captureHandler,
        CreateActivityAdditionCaseHandler activityAdditionHandler,
        CreateRegisterChangeCaseHandler registerChangeHandler,
        GetDocumentChecklistHandler checklistHandler,
        ApplicantAccess applicantAccess,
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
        _updateDraftHandler = updateDraftHandler;
        _captureHandler = captureHandler;
        _activityAdditionHandler = activityAdditionHandler;
        _registerChangeHandler = registerChangeHandler;
        _checklistHandler = checklistHandler;
        _applicantAccess = applicantAccess;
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

    // ── POST /api/v1/registration-cases/intake ────────────────────────────────

    /// <summary>
    /// Captures a complete new-registration application on behalf of an applicant who came to
    /// a SERVE office. The case starts as a draft so documents can be attached before submission.
    /// </summary>
    [HttpPost("intake")]
    [Authorize(Policy = Policies.CanManageCases)]
    [ProducesResponseType(typeof(CreateCaseResult), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CaptureApplication(
        [FromBody] ApplicationRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (!TryParseApplication(request, out var businessType, out var applicant, out var people, out var business, out var error))
            return BadRequest(new { error });

        try
        {
            var result = await _captureHandler.HandleAsync(
                new CaptureApplicationCommand(
                    request.LegalName,
                    businessType,
                    applicant,
                    ToInput(request.Address),
                    request.Activities.Select(ToInput).ToList(),
                    people,
                    GetCurrentUserId(),
                    request.ShareCapital,
                    business),
                cancellationToken);

            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    // ── PUT /api/v1/registration-cases/{id}/application ───────────────────────

    /// <summary>
    /// Replaces the application details while the case is a draft or returned for correction. Open to SERVE
    /// staff, and to applicants for their own applications.
    /// </summary>
    [HttpPut("{id:guid}/application")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateApplication(
        Guid id,
        [FromBody] ApplicationRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (!User.IsStaff() && !await _applicantAccess.OwnsCaseAsync(id, GetCurrentUserId(), cancellationToken))
            return Forbid();

        if (!TryParseApplication(request, out var businessType, out var applicant, out var people, out var business, out var error))
            return BadRequest(new { error });

        try
        {
            await _captureHandler.HandleAsync(
                new UpdateApplicationCommand(
                    id,
                    request.LegalName,
                    businessType,
                    applicant,
                    ToInput(request.Address),
                    request.Activities.Select(ToInput).ToList(),
                    people,
                    GetCurrentUserId(),
                    request.ShareCapital,
                    business),
                cancellationToken);
            return Ok(new { message = "Application details saved." });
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

    private static bool TryParseApplication(
        ApplicationRequest request,
        out BusinessType businessType,
        out ApplicantInput applicant,
        out List<PersonInput> people,
        out BusinessParticularsInput? business,
        out string? error)
    {
        applicant = null!;
        people = [];
        business = null;
        error = null;
        if (!Enum.TryParse(request.BusinessType, ignoreCase: true, out businessType))
        {
            error = $"Invalid business type '{request.BusinessType}'.";
            return false;
        }
        if (!Enum.TryParse<ApplicantCapacity>(request.Applicant.Capacity, ignoreCase: true, out var capacity))
        {
            error = $"Invalid applicant capacity '{request.Applicant.Capacity}'.";
            return false;
        }
        CommunicationLanguage? language = null;
        if (request.Applicant.PreferredLanguage is { } languageText)
        {
            if (!Enum.TryParse<CommunicationLanguage>(languageText, ignoreCase: true, out var parsed))
            {
                error = $"Invalid preferred language '{languageText}'.";
                return false;
            }
            language = parsed;
        }
        applicant = new ApplicantInput(
            request.Applicant.FullName,
            request.Applicant.IdentificationType,
            request.Applicant.IdentificationNumber,
            request.Applicant.PhoneNumber,
            request.Applicant.Email,
            capacity,
            request.Applicant.Nationality,
            request.Applicant.DateOfBirth,
            request.Applicant.ResidentialAddress,
            language);

        if (request.Business is { } b)
        {
            if (!Enum.TryParse<BusinessOrigin>(b.Origin, ignoreCase: true, out var origin))
            {
                error = $"Invalid business origin '{b.Origin}'.";
                return false;
            }
            business = new BusinessParticularsInput(origin, b.PhoneNumber, b.Email, b.ObjectClauseArticle, b.ExistingTaxIdentificationNumber);
        }

        return TryParsePeople(request.People, people, out error);
    }

    private static bool TryParsePeople(IEnumerable<PersonRequest> requests, List<PersonInput> people, out string? error)
    {
        error = null;
        foreach (var p in requests)
        {
            CivilStatus? civilStatus = null;
            if (p.CivilStatus is { } civilText)
            {
                if (!Enum.TryParse<CivilStatus>(civilText, ignoreCase: true, out var parsed))
                {
                    error = $"Invalid civil status '{civilText}'.";
                    return false;
                }
                civilStatus = parsed;
            }
            people.Add(new PersonInput(
                p.FullName, p.IdentificationNumber, p.Role, p.Nationality, p.CapitalContribution,
                p.IdentificationType, civilStatus, p.PersonalTaxIdentificationNumber, p.PhoneNumber));
        }
        return true;
    }

    private static AddressInput ToInput(AddressRequest a) =>
        new(a.Municipality, a.AdministrativePost, a.Suco, a.StreetAddress);

    private static ActivityInput ToInput(ActivityRequest a) => new(a.EconomicActivityId, a.IsPrimary);

    // ── POST /api/v1/registration-cases/amendments ─────────────────────────────

    /// <summary>
    /// Creates a new amendment case for an active or suspended business: name, legal form, address and share capital.
    /// </summary>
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

        // Applicants may only amend businesses they registered
        if (!User.IsStaff() && !await _applicantAccess.OwnsBusinessAsync(request.BusinessRecordId, userId, cancellationToken))
            return Forbid();

        try
        {
            var command = new CreateAmendmentCaseCommand(
                request.BusinessRecordId,
                request.LegalName,
                businessType,
                userId,
                request.ChangeReason,
                request.NewAddress is null ? null : ToInput(request.NewAddress),
                request.NewShareCapital,
                request.NewContributions?.Select(c => new ContributionInput(c.RepresentativeId, c.Amount)).ToList());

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

    // ── POST /api/v1/registration-cases/activity-additions ───────────────────

    /// <summary>Requests that catalog activities be added to a registered business (SERVE_F_1-14).</summary>
    [HttpPost("activity-additions")]
    [ProducesResponseType(typeof(CreateCaseResult), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateActivityAddition(
        [FromBody] CreateActivityAdditionRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetCurrentUserId();
        if (userId == Guid.Empty) return Unauthorized();

        // Applicants may only change businesses they registered
        if (!User.IsStaff() && !await _applicantAccess.OwnsBusinessAsync(request.BusinessRecordId, userId, cancellationToken))
            return Forbid();

        try
        {
            var result = await _activityAdditionHandler.HandleAsync(
                new CreateActivityAdditionCaseCommand(
                    request.BusinessRecordId,
                    request.Activities.Select(ToInput).ToList(),
                    userId,
                    request.Notes),
                cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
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

    // ── POST /api/v1/registration-cases/register-changes ─────────────────────

    /// <summary>
    /// Requests a change to a registered business's activities, owners or representatives. The register only
    /// changes once the application has been reviewed and approved.
    /// </summary>
    [HttpPost("register-changes")]
    [Authorize(Policy = Policies.CanManageCases)]
    [ProducesResponseType(typeof(CreateCaseResult), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateRegisterChange(
        [FromBody] CreateRegisterChangeRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var people = new List<PersonInput>();
        if (!TryParsePeople(request.AddPeople ?? [], people, out var error))
            return BadRequest(new { error });

        try
        {
            var result = await _registerChangeHandler.HandleAsync(
                new CreateRegisterChangeCaseCommand(
                    request.BusinessRecordId,
                    (request.AddActivities ?? []).Select(ToInput).ToList(),
                    request.EndActivityIds ?? [],
                    people,
                    request.RemoveRepresentativeIds ?? [],
                    request.ChangeReason,
                    GetCurrentUserId()),
                cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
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

        // Applicants may only renew businesses they registered
        if (!User.IsStaff() && !await _applicantAccess.OwnsBusinessAsync(request.BusinessRecordId, userId, cancellationToken))
            return Forbid();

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
    /// <param name="status">One status, or several separated by commas (e.g. "Submitted,InReview").</param>
    /// <param name="searchTerm">Matches the case reference or the business's legal name.</param>
    /// <param name="overdue">Only applications SERVE holds past their processing deadline.</param>
    [HttpGet]
    [ProducesResponseType(typeof(GetCasesResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? status = null,
        [FromQuery] Guid? applicantId = null,
        [FromQuery] Guid? assignedToUserId = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        [FromQuery] string? searchTerm = null,
        [FromQuery] bool overdue = false,
        CancellationToken cancellationToken = default)
    {
        var statusFilter = new List<CaseStatus>();
        if (!string.IsNullOrWhiteSpace(status))
        {
            foreach (var part in status.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (!Enum.TryParse<CaseStatus>(part, ignoreCase: true, out var parsed))
                    return BadRequest(new { error = $"Invalid status value '{part}'." });
                statusFilter.Add(parsed);
            }
        }

        // If user is solely an Applicant, restrict to their own cases
        var userId = GetCurrentUserId();
        if (!User.IsStaff())
        {
            applicantId = userId;
        }

        var query = new GetCasesQuery(statusFilter, applicantId, assignedToUserId, page, pageSize, searchTerm, overdue);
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
        if (!User.IsStaff())
        {
            if (caseDetail.ApplicantId != userId)
                return Forbid();

            // Applicants see what is addressed to them (status, correction requests, decision
            // reasons) but not SERVE's internal working: reviewer findings, completeness notes,
            // or who the case is assigned to.
            caseDetail = caseDetail with
            {
                AssignedToUserId = null,
                Assignments = [],
                CompletenessReviews = [],
                Reviews = [],
            };
        }

        return Ok(caseDetail);
    }

    // ── PUT /api/v1/registration-cases/{id} ───────────────────────────────────

    /// <summary>Updates the business name and type of the applicant's own draft.</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateDraft(
        Guid id,
        [FromBody] UpdateDraftRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (!Enum.TryParse<BusinessType>(request.BusinessType, ignoreCase: true, out var businessType))
            return BadRequest(new { error = $"Invalid business type '{request.BusinessType}'." });

        var userId = GetCurrentUserId();
        if (userId == Guid.Empty) return Unauthorized();

        // Only the applicant edits their draft; staff record findings instead
        if (!await _applicantAccess.OwnsCaseAsync(id, userId, cancellationToken))
            return Forbid();

        try
        {
            await _updateDraftHandler.HandleAsync(
                new UpdateDraftCommand(id, request.LegalName, businessType, userId),
                cancellationToken);
            return Ok(new { message = "Draft updated." });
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

    // ── GET /api/v1/registration-cases/{id}/document-checklist ────────────────

    /// <summary>Documents SERVE requires for this application's legal form, and which are on file.</summary>
    [HttpGet("{id:guid}/document-checklist")]
    [ProducesResponseType(typeof(DocumentChecklistDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDocumentChecklist(Guid id, CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        if (!User.IsStaff() && !await _applicantAccess.OwnsCaseAsync(id, userId, cancellationToken))
            return Forbid();

        var checklist = await _checklistHandler.HandleAsync(new GetDocumentChecklistQuery(id), cancellationToken);
        return checklist is null
            ? NotFound(new { error = $"Registration case '{id}' was not found." })
            : Ok(checklist);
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

        if (!User.IsStaff() && !await _applicantAccess.OwnsCaseAsync(id, userId, cancellationToken))
            return Forbid();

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

public sealed record ApplicationRequest(
    [Required][MaxLength(200)] string LegalName,
    [Required] string BusinessType,
    [Required] ApplicantRequest Applicant,
    [Required] AddressRequest Address,
    [Required][MaxLength(20)] List<ActivityRequest> Activities,
    [Required][MaxLength(50)] List<PersonRequest> People,
    [Range(0.01, 1_000_000_000)] decimal? ShareCapital = null,
    BusinessParticularsRequest? Business = null);

public sealed record ApplicantRequest(
    [Required][MaxLength(200)] string FullName,
    [Required][MaxLength(50)] string IdentificationType,
    [Required][MaxLength(50)] string IdentificationNumber,
    [MaxLength(50)] string? PhoneNumber,
    [MaxLength(256)][EmailAddress] string? Email,
    [Required] string Capacity,
    [MaxLength(100)] string? Nationality = null,
    DateOnly? DateOfBirth = null,
    [MaxLength(300)] string? ResidentialAddress = null,
    string? PreferredLanguage = null);

/// <summary>The business's origin, contacts and statute reference (SERVE_F_1-3 page 2).</summary>
public sealed record BusinessParticularsRequest(
    [Required] string Origin,
    [MaxLength(50)] string? PhoneNumber = null,
    [MaxLength(256)][EmailAddress] string? Email = null,
    [MaxLength(20)] string? ObjectClauseArticle = null,
    [MaxLength(50)] string? ExistingTaxIdentificationNumber = null);

public sealed record AddressRequest(
    [Required][MaxLength(100)] string Municipality,
    [MaxLength(100)] string? AdministrativePost,
    [MaxLength(100)] string? Suco,
    [Required][MaxLength(300)] string StreetAddress);

public sealed record ActivityRequest(
    [Required] Guid EconomicActivityId,
    bool IsPrimary);

public sealed record PersonRequest(
    [Required][MaxLength(200)] string FullName,
    [Required][MaxLength(50)] string IdentificationNumber,
    [Required][MaxLength(100)] string Role,
    [MaxLength(100)] string? Nationality,
    [Range(0.01, 1_000_000_000)] decimal? CapitalContribution = null,
    [MaxLength(50)] string? IdentificationType = null,
    string? CivilStatus = null,
    [MaxLength(50)] string? PersonalTaxIdentificationNumber = null,
    [MaxLength(50)] string? PhoneNumber = null);

public sealed record UpdateDraftRequest(
    [Required][MaxLength(200)] string LegalName,
    [Required] string BusinessType);

public sealed record CreateAmendmentCaseRequest(
    [Required] Guid BusinessRecordId,
    [Required][MaxLength(200)] string LegalName,
    [Required] string BusinessType,
    [Required][MaxLength(2000)] string ChangeReason,
    // Left out when they stay the same
    AddressRequest? NewAddress = null,
    [Range(0.01, 1_000_000_000_000)] decimal? NewShareCapital = null,
    [MaxLength(100)] List<ContributionRequest>? NewContributions = null);

/// <summary>What one of the business's current people holds of the new share capital; anyone left out holds none.</summary>
public sealed record ContributionRequest(
    [Required] Guid RepresentativeId,
    [Range(0.01, 1_000_000_000_000)] decimal Amount);

public sealed record CreateActivityAdditionRequest(
    [Required] Guid BusinessRecordId,
    [Required][MinLength(1)][MaxLength(20)] List<ActivityRequest> Activities,
    [MaxLength(2000)] string? Notes = null);

public sealed record CreateRegisterChangeRequest(
    [Required] Guid BusinessRecordId,
    [Required][MaxLength(2000)] string ChangeReason,
    [MaxLength(20)] List<ActivityRequest>? AddActivities = null,
    [MaxLength(50)] List<Guid>? EndActivityIds = null,
    [MaxLength(50)] List<PersonRequest>? AddPeople = null,
    [MaxLength(50)] List<Guid>? RemoveRepresentativeIds = null);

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
