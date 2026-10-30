using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServeDigital.Application.Authorization;
using ServeDigital.Application.Cases.Queries.GetApplicationForm;
using ServeDigital.Application.Certificates;
using System.Security.Claims;

namespace ServeDigital.Api.Controllers;

/// <summary>
/// Issues SERVE's certificates as PDF: the registration certificate (Certidão do Registo Comercial),
/// endorsements (averbamentos) for approved changes, and activity authorizations (DL 34/2017). Each
/// issue is archived as a document; download it from <c>/api/v1/documents/{id}/download</c>.
/// Also prints the pre-filled application form SERVE_F_1-3 for the applicant to sign.
/// </summary>
[ApiController]
[Route("api/v1")]
[Authorize]
public class CertificatesController : ControllerBase
{
    private readonly IssueCertificateHandler _handler;
    private readonly GetApplicationFormHandler _formHandler;

    public CertificatesController(IssueCertificateHandler handler, GetApplicationFormHandler formHandler)
    {
        _handler = handler;
        _formHandler = formHandler;
    }

    /// <summary>The application form SERVE_F_1-3, filled in from the captured application, as a PDF to print and sign.</summary>
    [HttpGet("registration-cases/{caseId:guid}/application-form")]
    [Authorize(Policy = Policies.CanManageCases)]
    [Produces("application/pdf")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ApplicationForm(Guid caseId, CancellationToken cancellationToken = default)
    {
        try
        {
            var form = await _formHandler.HandleAsync(new GetApplicationFormQuery(caseId), cancellationToken);
            return File(form.Content, "application/pdf", form.FileName);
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
