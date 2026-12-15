using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PayLink.Api.Features.AccountsWallet.Controllers;
using PayLink.Api.Features.Payments.DTOs;
using PayLink.Api.Features.Payments.Services;
namespace PayLink.Api.Features.Payments.Controllers;

[ApiController]
[LocalDemo]
[Authorize]
[Route("api/payments")]
public sealed class PaymentsController : ControllerBase
{
    private readonly PaymentOrchestrator _payments;
    public PaymentsController(PaymentOrchestrator payments) => _payments = payments;

    [HttpPost]
    public async Task<IActionResult> Pay([FromBody] PaymentRequest request, CancellationToken cancellationToken)
    {
        var actor = GetActorId();
        var result = await _payments.PayAsync(request, actor, cancellationToken);
        return result.Status.ToString() == "Rejected" ? Conflict(result) : Ok(result);
    }

    [HttpGet("{reference}")]
    [Authorize(Roles = "Admin,Support")]
    public async Task<IActionResult> GetByReference(string reference, CancellationToken cancellationToken)
    {
        var payment = await _payments.GetByReferenceAsync(reference, cancellationToken);
        return payment == null ? NotFound() : Ok(payment);
    }

    [HttpGet("{paymentId:guid}/history")]
    [Authorize(Roles = "Admin,Support")]
    public async Task<IActionResult> History(Guid paymentId, CancellationToken cancellationToken) =>
        Ok(await _payments.GetHistoryAsync(paymentId, cancellationToken));

    [HttpPost("{paymentId:guid}/query-unknown")]
    [Authorize(Roles = "Admin,Support")]
    public async Task<IActionResult> QueryUnknown(Guid paymentId, CancellationToken cancellationToken)
    {
        var result = await _payments.QueryUnknownAsync(paymentId, GetActorId(), cancellationToken);
        return Ok(result);
    }

    private Guid GetActorId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var id) ? id : throw new UnauthorizedAccessException("Authenticated account ID is missing.");
    }
}
