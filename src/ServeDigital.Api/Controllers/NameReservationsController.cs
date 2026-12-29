using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ServeDigital.Api.Security;
using ServeDigital.Application.Authorization;
using ServeDigital.Application.BusinessRecords.Queries.VerifyBusiness;
using ServeDigital.Application.NameReservations;
using ServeDigital.Application.NameReservations.Commands;
using ServeDigital.Application.NameReservations.Queries;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace ServeDigital.Api.Controllers;

/// <summary>
/// Business name reservations and Certificates of Admissibility (CAF). Applicants request names and
/// see their own requests; staff see all requests and decide them.
/// </summary>
[ApiController]
[Route("api/v1/name-reservations")]
[Authorize]
public class NameReservationsController : ControllerBase
{
    private readonly RequestNameReservationHandler _requestHandler;
    private readonly DecideNameReservationHandler _decideHandler;
    private readonly GetNameReservationsHandler _listHandler;

    public NameReservationsController(
        RequestNameReservationHandler requestHandler,
        DecideNameReservationHandler decideHandler,
        GetNameReservationsHandler listHandler)
    {
        _requestHandler = requestHandler;
        _decideHandler = decideHandler;
        _listHandler = listHandler;
    }

    /// <summary>
    /// Requests a name. Staff may set <c>approveNow</c> to issue the certificate immediately at the counter.
    /// Returns 409 when the name clashes with a registered business or another live reservation.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(NameReservationDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        [FromBody] RequestNameReservationRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetCurrentUserId();
        if (userId == Guid.Empty) return Unauthorized();

        var staff = User.IsStaff();
        if (request.ApproveNow && !staff)
            return Forbid();

        try
        {
            var result = await _requestHandler.HandleAsync(
                new RequestNameReservationCommand(request.Name, staff ? request.HolderName : null, userId, request.ApproveNow),
                cancellationToken);
            return StatusCode(StatusCodes.Status201Created, result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { error = ex.Message });
        }
    }

    /// <summary>Lists name requests: all of them for staff, only the caller's own for applicants.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(GetNameReservationsResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(
        [FromQuery] string? state = null,
        [FromQuery] string? searchTerm = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var requester = User.IsStaff() ? (Guid?)null : GetCurrentUserId();
        var result = await _listHandler.HandleAsync(
            new GetNameReservationsQuery(state, searchTerm, requester, page, pageSize),
            cancellationToken);
        return Ok(result);
    }

    [HttpPost("{id:guid}/approve")]
    [Authorize(Policy = Policies.CanManageCases)]
    [ProducesResponseType(typeof(NameReservationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Approve(Guid id, CancellationToken cancellationToken = default) =>
        DecideAsync(new DecideNameReservationCommand(id, true, null, GetCurrentUserId()), cancellationToken);

    [HttpPost("{id:guid}/reject")]
    [Authorize(Policy = Policies.CanManageCases)]
    [ProducesResponseType(typeof(NameReservationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Reject(
        Guid id,
        [FromBody] RejectNameReservationRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);
        return await DecideAsync(new DecideNameReservationCommand(id, false, request.Reason, GetCurrentUserId()), cancellationToken);
    }

    private async Task<IActionResult> DecideAsync(DecideNameReservationCommand command, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _decideHandler.HandleAsync(command, cancellationToken));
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
            return Conflict(new { error = ex.Message });
        }
    }

    private Guid GetCurrentUserId()
    {
        var idStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(idStr, out var id) ? id : Guid.Empty;
    }
}

/// <summary>SERVE's public name check: registered and reserved business names, without personal data.</summary>
[ApiController]
[Route("api/v1/public/names")]
[AllowAnonymous]
[EnableRateLimiting("public-lookup")]
public class PublicNamesController : ControllerBase
{
    private readonly SearchPublicNamesHandler _handler;

    public PublicNamesController(SearchPublicNamesHandler handler)
    {
        _handler = handler;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PublicNameSearchResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Search(
        [FromQuery][Required][MaxLength(200)] string search,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);
        return Ok(await _handler.HandleAsync(new SearchPublicNamesQuery(search), cancellationToken));
    }
}

/// <summary>Public verification that a business number (NUE) belongs to a registered business.</summary>
[ApiController]
[Route("api/v1/public/businesses")]
[AllowAnonymous]
[EnableRateLimiting("public-lookup")]
public class PublicBusinessesController : ControllerBase
{
    private readonly VerifyBusinessHandler _handler;

    public PublicBusinessesController(VerifyBusinessHandler handler)
    {
        _handler = handler;
    }

    [HttpGet("{businessNumber}")]
    [ProducesResponseType(typeof(PublicBusinessDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Verify(string businessNumber, CancellationToken cancellationToken = default)
    {
        if (businessNumber.Length > 50)
            return NotFound();
        var business = await _handler.HandleAsync(new VerifyBusinessQuery(businessNumber), cancellationToken);
        return business is null
            ? NotFound(new { error = "No registered business has this number." })
            : Ok(business);
    }
}

public sealed record RequestNameReservationRequest(
    [Required][MaxLength(200)] string Name,
    [MaxLength(200)] string? HolderName = null,
    bool ApproveNow = false);

public sealed record RejectNameReservationRequest([Required][MaxLength(1000)] string Reason);
