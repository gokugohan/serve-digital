using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Authorization;
using ServeDigital.Infrastructure.Persistence;

namespace ServeDigital.Api.Controllers;

/// <summary>
/// Read-only user directory for staff. Lets back-office screens show names instead of user IDs
/// and lets supervisors pick an officer when assigning work.
/// </summary>
[ApiController]
[Route("api/v1/users")]
[Authorize(Policy = Policies.CanViewBusinessRecords)] // Staff only: Administrator, RegistrationOfficer, Supervisor
public class UsersController : ControllerBase
{
    private const int MaxIds = 200;

    private readonly ApplicationDbContext _db;

    public UsersController(ApplicationDbContext db)
    {
        _db = db;
    }

    // ── GET /api/v1/users ─────────────────────────────────────────────────────

    /// <summary>Lists users, optionally filtered by role and/or a set of user IDs.</summary>
    /// <param name="role">Only users in this role (e.g. RegistrationOfficer).</param>
    /// <param name="ids">Only these user IDs (comma-separated, at most 200).</param>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<UserDirectoryEntryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetUsers(
        [FromQuery] string? role,
        [FromQuery] string? ids,
        CancellationToken cancellationToken = default)
    {
        var idFilter = new List<Guid>();
        if (!string.IsNullOrWhiteSpace(ids))
        {
            foreach (var part in ids.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (!Guid.TryParse(part, out var id))
                    return BadRequest(new { error = $"Invalid user id '{part}'." });
                idFilter.Add(id);
            }

            if (idFilter.Count > MaxIds)
                return BadRequest(new { error = $"At most {MaxIds} ids can be requested at once." });
        }

        var users = _db.Users.AsNoTracking();

        if (idFilter.Count > 0)
            users = users.Where(u => idFilter.Contains(u.Id));

        if (!string.IsNullOrWhiteSpace(role))
        {
            users = users.Where(u => _db.UserRoles.Any(ur =>
                ur.UserId == u.Id &&
                _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == role)));
        }

        var rows = await users
            .OrderBy(u => u.DisplayName)
            .Select(u => new
            {
                u.Id,
                u.DisplayName,
                u.Email,
                u.IsActive,
                Roles = _db.UserRoles
                    .Where(ur => ur.UserId == u.Id)
                    .Join(_db.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => r.Name!)
                    .ToList(),
            })
            .ToListAsync(cancellationToken);

        var result = rows
            .Select(u => new UserDirectoryEntryDto(u.Id, u.DisplayName, u.Email ?? string.Empty, u.Roles, u.IsActive))
            .ToList();

        return Ok(result);
    }
}

public sealed record UserDirectoryEntryDto(
    Guid Id,
    string DisplayName,
    string Email,
    IReadOnlyList<string> Roles,
    bool IsActive);
