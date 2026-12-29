using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServeDigital.Application.Authorization;
using ServeDigital.Application.Settings;

namespace ServeDigital.Api.Controllers;

/// <summary>
/// Configuration &gt; Process rules. Anyone signed in can read them, so the screens can explain what is needed;
/// only administrators can change them.
/// </summary>
[ApiController]
[Route("api/v1/process-settings")]
[Authorize]
public class ProcessSettingsController : ControllerBase
{
    private readonly ProcessSettingsService _settings;

    public ProcessSettingsController(ProcessSettingsService settings)
    {
        _settings = settings;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ProcessSettingsDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken) =>
        Ok(await _settings.GetAsync(cancellationToken));

    [HttpPut]
    [Authorize(Policy = Policies.CanManageConfiguration)]
    [ProducesResponseType(typeof(ProcessSettingsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Update([FromBody] UpdateProcessSettingsRequest request, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actor)) return Unauthorized();
        return Ok(await _settings.UpdateAsync(
            new ProcessSettingsDto(request.RequireNameCertificateForNameChange!.Value, request.RequireCertificateBeforeActivation!.Value),
            actor, cancellationToken));
    }
}

/// <summary>Both rules must be given, so that a missing one is never read as "off".</summary>
public sealed record UpdateProcessSettingsRequest(
    [Required] bool? RequireNameCertificateForNameChange,
    [Required] bool? RequireCertificateBeforeActivation);
