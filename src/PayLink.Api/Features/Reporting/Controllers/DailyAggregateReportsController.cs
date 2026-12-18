using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PayLink.Api.Features.Reporting.Services;

namespace PayLink.Api.Features.Reporting.Controllers;

[ApiController]
[Authorize(Roles = "Admin,Support")]
[Route("api/reports/daily-aggregates")]
public sealed class DailyAggregateReportsController : ControllerBase
{
    private readonly DailyAggregateReportService _reports;

    public DailyAggregateReportsController(DailyAggregateReportService reports) =>
        _reports = reports;

    [HttpGet]
    public async Task<IActionResult> Get(
        [FromQuery] DateTime startUtc,
        [FromQuery] DateTime endUtc,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _reports.GetAsync(startUtc, endUtc, cancellationToken));
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
    }
}
