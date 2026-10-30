using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServeDigital.Application.Activities;
using ServeDigital.Application.Activities.Commands.SetActivityStatus;
using ServeDigital.Application.Activities.Commands.UpdateActivity;
using ServeDigital.Application.Activities.Queries.GetActivities;
using ServeDigital.Application.Activities.Queries.GetClassification;
using ServeDigital.Application.Authorization;
using ServeDigital.Domain.Registry;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace ServeDigital.Api.Controllers;

/// <summary>
/// The economic activity catalog: the classes of the Classificação das Atividades Económicas de
/// Timor-Leste (Decree-Law 83/2022), seeded by migration. Officers and applicants select from it;
/// Administrators set licensing guidance and retire or reactivate classes, but cannot add or rename them.
/// </summary>
[ApiController]
[Route("api/v1/activities")]
[Authorize]
public class ActivitiesController : ControllerBase
{
    private readonly GetActivitiesHandler _getActivitiesHandler;
    private readonly GetClassificationHandler _classificationHandler;
    private readonly UpdateActivityHandler _updateHandler;
    private readonly SetActivityStatusHandler _statusHandler;

    public ActivitiesController(
        GetActivitiesHandler getActivitiesHandler,
        GetClassificationHandler classificationHandler,
        UpdateActivityHandler updateHandler,
        SetActivityStatusHandler statusHandler)
    {
        _getActivitiesHandler = getActivitiesHandler;
        _classificationHandler = classificationHandler;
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

    /// <summary>
    /// The catalog as the decree lists it: sections, divisions, groups and their classes. By default only
    /// active classes, for browsing in selection pickers.
    /// </summary>
    [HttpGet("classification")]
    [ProducesResponseType(typeof(IReadOnlyList<ClassificationSectionDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetClassification(
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        var result = await _classificationHandler.HandleAsync(new GetClassificationQuery(includeInactive), cancellationToken);
        return Ok(result);
    }

    /// <summary>Sets an activity's sector-licence guidance. Code and name are the decree's and cannot change.</summary>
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
        if (!TryParseRisk(request.RiskLevel, out var risk))
            return BadRequest(new { error = $"Invalid risk level '{request.RiskLevel}'." });

        try
        {
            var result = await _updateHandler.HandleAsync(
                new UpdateActivityCommand(
                    id,
                    GetCurrentUserId(),
                    request.RequiresSectorLicence,
                    request.LicensingAuthority,
                    risk),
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

    private static bool TryParseRisk(string? value, out ActivityRiskLevel risk)
    {
        risk = ActivityRiskLevel.Unclassified;
        return string.IsNullOrWhiteSpace(value) || Enum.TryParse(value, ignoreCase: true, out risk);
    }

    private Guid GetCurrentUserId()
    {
        var idStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(idStr, out var id) ? id : Guid.Empty;
    }
}

public sealed record UpdateActivityRequest(
    bool RequiresSectorLicence = false,
    [MaxLength(200)] string? LicensingAuthority = null,
    [MaxLength(20)] string? RiskLevel = null);
