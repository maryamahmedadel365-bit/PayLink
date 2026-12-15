using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using PayLink.Api.Features.AccountsWallet.Controllers;
using PayLink.Api.Features.Payments.DTOs;
using PayLink.Api.Features.Payments.Services;
namespace PayLink.Api.Features.Payments.Controllers;

[ApiController]
[LocalDemo]
[Authorize(Roles = "Admin,Support")]
[Route("api/reconciliation")]
public sealed class ReconciliationController : ControllerBase
{
    private readonly ReconciliationService _reconciliation;
    public ReconciliationController(ReconciliationService reconciliation) => _reconciliation = reconciliation;

    [HttpPost("run")]
    public async Task<IActionResult> Run([FromBody] List<SettlementRecordDto> records, CancellationToken cancellationToken)
    {
        var actorValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(actorValue, out var actorId))
            throw new UnauthorizedAccessException("Authenticated staff account ID is missing.");
        var report = await _reconciliation.ReconcileAsync(records, actorId, cancellationToken);
        return Ok(report);
    }

    [HttpGet("{reportId:guid}/differences")]
    public async Task<IActionResult> Differences(Guid reportId, CancellationToken cancellationToken) =>
        Ok(await _reconciliation.GetDifferencesAsync(reportId, cancellationToken));
}
