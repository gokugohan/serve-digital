using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Authorization;
using ServeDigital.Application.Common.Interfaces;
using System.Security.Claims;

namespace ServeDigital.Api.Controllers;

/// <summary>Businesses owned by the signed-in applicant (created by their approved registrations).</summary>
[ApiController]
[Route("api/v1/my/businesses")]
[Authorize]
public class MyBusinessesController : ControllerBase
{
    private readonly IApplicationDbContext _db;
    private readonly ApplicantAccess _applicantAccess;

    public MyBusinessesController(IApplicationDbContext db, ApplicantAccess applicantAccess)
    {
        _db = db;
        _applicantAccess = applicantAccess;
    }

    // ── GET /api/v1/my/businesses ─────────────────────────────────────────────

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<MyBusinessDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMine(CancellationToken cancellationToken = default)
    {
        var idStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(idStr, out var userId)) return Unauthorized();

        var owned = _applicantAccess.OwnedBusinessIds(userId);

        var rows = await _db.BusinessRecords
            .AsNoTracking()
            .Where(b => owned.Contains(b.Id))
            .OrderBy(b => b.LegalName)
            .Select(b => new MyBusinessDto(
                b.Id,
                b.BusinessNumber,
                b.LegalName,
                b.BusinessType.ToString(),
                b.Status.ToString(),
                b.CreatedAtUtc,
                b.ExpirationDateUtc,
                // An amendment or renewal already in progress blocks starting another one
                _db.RegistrationCases.Any(c =>
                    c.BusinessRecordId == b.Id &&
                    c.Status != Domain.CaseManagement.CaseStatus.Approved &&
                    c.Status != Domain.CaseManagement.CaseStatus.Rejected &&
                    c.Status != Domain.CaseManagement.CaseStatus.Closed &&
                    c.CaseType != Domain.CaseManagement.CaseType.NewRegistration)))
            .ToListAsync(cancellationToken);

        return Ok(rows);
    }
}

public sealed record MyBusinessDto(
    Guid Id,
    string? BusinessNumber,
    string LegalName,
    string BusinessType,
    string Status,
    DateTime CreatedAtUtc,
    DateTime? ExpirationDateUtc,
    bool HasOpenApplication);
