using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServeDigital.Application.Authorization;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Infrastructure.Registry;
using System.Security.Claims;

namespace ServeDigital.Api.Controllers;

/// <summary>
/// Configuration &gt; Load data: brings the businesses SERVE, I.P. registered before this platform into the register,
/// one business type at a time. Administrators only.
/// </summary>
[ApiController]
[Route("api/v1/admin/legacy-import")]
[Authorize(Policy = Policies.CanManageConfiguration)]
public class LegacyImportController : ControllerBase
{
    private readonly LegacyRegisterImportService _import;
    private readonly IAuditService _audit;
    private readonly IApplicationDbContext _db;

    public LegacyImportController(LegacyRegisterImportService import, IAuditService audit, IApplicationDbContext db)
    {
        _import = import;
        _audit = audit;
        _db = db;
    }

    /// <summary>The lists available on this server, with how many of their businesses are already loaded.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(LegacyListsResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var lists = await _import.ListAsync(cancellationToken);
        return Ok(new LegacyListsResponse(_import.DataPath is not null, lists));
    }

    /// <summary>Loads one list. Safe to repeat: businesses already loaded are skipped.</summary>
    [HttpPost("{key}/load")]
    [ProducesResponseType(typeof(LegacyLoadResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Load(string key, CancellationToken cancellationToken)
    {
        var actor = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : (Guid?)null;
        var result = await _import.LoadAsync(key, cancellationToken);
        if (result is null) return NotFound(new { error = "That list is not available on this server." });

        await _audit.RecordAsync("LegacyRegisterLoaded", "BusinessRecord", key, actor,
            detail: $"{result.Inserted} inserted, {result.Skipped} already present", cancellationToken: cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        return Ok(result);
    }
}

/// <summary>Whether a data folder is configured, and the lists found in it.</summary>
public sealed record LegacyListsResponse(bool Configured, IReadOnlyList<LegacyListInfo> Lists);
