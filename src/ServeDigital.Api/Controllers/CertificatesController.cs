using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServeDigital.Application.Authorization;
using ServeDigital.Application.Certificates;
using System.Security.Claims;

namespace ServeDigital.Api.Controllers;

/// <summary>
/// Issues SERVE's certificates as PDF: the registration certificate (Certidão do Registo Comercial),
/// endorsements (averbamentos) for approved changes, and activity authorizations (DL 34/2017). Each
/// issue is archived as a document; download it from <c>/api/v1/documents/{id}/download</c>.
/// </summary>
[ApiController]
[Route("api/v1")]
[Authorize]
public class CertificatesController : ControllerBase
{
    private readonly IssueCertificateHandler _handler;

    public CertificatesController(IssueCertificateHandler handler)
    {
        _handler = handler;
    }

    [HttpPost("business-records/{id:guid}/certificates/registration")]
    [Authorize(Policy = Policies.CanManageBusinessRecords)]
    [ProducesResponseType(typeof(IssuedCertificateResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<IActionResult> IssueRegistration(Guid id, CancellationToken cancellationToken = default) =>
        Issue(() => _handler.HandleAsync(new IssueRegistrationCertificateCommand(id, GetCurrentUserId()), cancellationToken));

    [HttpPost("business-records/{id:guid}/certificates/authorization")]
    [Authorize(Policy = Policies.CanManageBusinessRecords)]
    [ProducesResponseType(typeof(IssuedCertificateResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<IActionResult> IssueAuthorization(Guid id, CancellationToken cancellationToken = default) =>
        Issue(() => _handler.HandleAsync(new IssueActivityAuthorizationCommand(id, GetCurrentUserId()), cancellationToken));

    [HttpPost("registration-cases/{caseId:guid}/certificates/endorsement")]
    [Authorize(Policy = Policies.CanManageCases)]
    [ProducesResponseType(typeof(IssuedCertificateResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<IActionResult> IssueEndorsement(Guid caseId, CancellationToken cancellationToken = default) =>
        Issue(() => _handler.HandleAsync(new IssueEndorsementCommand(caseId, GetCurrentUserId()), cancellationToken));

    private async Task<IActionResult> Issue(Func<Task<IssuedCertificateResult>> issue)
    {
        try
        {
            return Ok(await issue());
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
