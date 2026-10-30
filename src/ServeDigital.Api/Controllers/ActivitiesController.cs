using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServeDigital.Application.Activities;
using ServeDigital.Application.Activities.Commands.CreateActivity;
using ServeDigital.Application.Activities.Commands.SetActivityStatus;
using ServeDigital.Application.Activities.Commands.UpdateActivity;
using ServeDigital.Application.Activities.Queries.GetActivities;
using ServeDigital.Application.Authorization;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace ServeDigital.Api.Controllers;

/// <summary>
/// SERVE's economic activity catalog (Doc 05 FR-027). Officers and applicants select an
/// activity from this catalog when capturing applications; only Administrators manage it.
/// </summary>
[ApiController]
[Route("api/v1/activities")]
[Authorize]
public class ActivitiesController : ControllerBase
{
    private readonly GetActivitiesHandler _getActivitiesHandler;
    private readonly CreateActivityHandler _createHandler;
    private readonly UpdateActivityHandler _updateHandler;
    private readonly SetActivityStatusHandler _statusHandler;

    public ActivitiesController(
        GetActivitiesHandler getActivitiesHandler,
        CreateActivityHandler createHandler,
        UpdateActivityHandler updateHandler,
        SetActivityStatusHandler statusHandler)
    {
        _getActivitiesHandler = getActivitiesHandler;
        _createHandler = createHandler;
        _updateHandler = updateHandler;
        _statusHandler = statusHandler;
    }

    /// <summary>Lists catalog activities. By default only active ones, for use in selection pickers.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ActivityDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        var result = await _getActivitiesHandler.HandleAsync(new GetActivitiesQuery(includeInactive), cancellationToken);
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Policy = Policies.CanManageActivities)]
    [ProducesResponseType(typeof(ActivityDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(
        [FromBody] CreateActivityRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            var result = await _createHandler.HandleAsync(
                new CreateActivityCommand(request.Code, request.Name, GetCurrentUserId()),
                cancellationToken);
            return StatusCode(StatusCodes.Status201Created, result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Policies.CanManageActivities)]
    [ProducesResponseType(typeof(ActivityDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateActivityRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            var result = await _updateHandler.HandleAsync(
                new UpdateActivityCommand(id, request.Code, request.Name, GetCurrentUserId()),
                cancellationToken);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("{id:guid}/retire")]
    [Authorize(Policy = Policies.CanManageActivities)]
    [ProducesResponseType(typeof(ActivityDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Retire(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _statusHandler.HandleAsync(new RetireActivityCommand(id, GetCurrentUserId()), cancellationToken);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("{id:guid}/reactivate")]
    [Authorize(Policy = Policies.CanManageActivities)]
    [ProducesResponseType(typeof(ActivityDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Reactivate(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _statusHandler.HandleAsync(new ReactivateActivityCommand(id, GetCurrentUserId()), cancellationToken);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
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

public sealed record CreateActivityRequest(
    [Required][MaxLength(20)] string Code,
    [Required][MaxLength(500)] string Name);

public sealed record UpdateActivityRequest(
    [Required][MaxLength(20)] string Code,
    [Required][MaxLength(500)] string Name);
