using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServeDigital.Application.Authorization;
using ServeDigital.Application.Reporting.Queries.GetDashboardSummary;

namespace ServeDigital.Api.Controllers;

[ApiController]
[Route("api/v1/dashboard")]
[Authorize(Policy = Policies.CanViewReports)]
public class DashboardController : ControllerBase
{
    private readonly GetDashboardSummaryHandler _summaryHandler;
    private readonly ILogger<DashboardController> _logger;

    public DashboardController(
        GetDashboardSummaryHandler summaryHandler,
        ILogger<DashboardController> logger)
    {
        _summaryHandler = summaryHandler;
        _logger = logger;
    }

    /// <summary>Retrieves an operational summary dashboard of cases, records, and activity.</summary>
    [HttpGet("summary")]
    [ProducesResponseType(typeof(DashboardSummaryDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSummary(CancellationToken cancellationToken = default)
    {
        var result = await _summaryHandler.HandleAsync(new GetDashboardSummaryQuery(), cancellationToken);
        return Ok(result);
    }
}
