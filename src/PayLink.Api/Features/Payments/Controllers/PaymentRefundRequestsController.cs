using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PayLink.Api.Features.Payments.DTOs;
using PayLink.Api.Features.Payments.Services;

namespace PayLink.Api.Features.Payments.Controllers;

[ApiController]
[Authorize]
[Route("api/payments/{paymentId:guid}/refund-requests")]
public sealed class PaymentRefundRequestsController(PaymentRefundRequestService refunds) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> Create(Guid paymentId, CreateRefundRequest request, CancellationToken ct) =>
        Ok(await refunds.CreateAsync(paymentId, ActorId, request, ct));

    [HttpPost("{requestId:guid}/approve")]
    [Authorize(Roles = "Admin,Support")]
    public async Task<IActionResult> Approve(Guid paymentId, Guid requestId, CancellationToken ct) =>
        Ok(await Decide(paymentId, requestId, true, ct));

    [HttpPost("{requestId:guid}/reject")]
    [Authorize(Roles = "Admin,Support")]
    public async Task<IActionResult> Reject(Guid paymentId, Guid requestId, CancellationToken ct) =>
        Ok(await Decide(paymentId, requestId, false, ct));

    private Task<RefundRequestResponse> Decide(Guid paymentId, Guid requestId, bool approve, CancellationToken ct) =>
        refunds.DecideAsync(paymentId, requestId, ActorId, approve, ct);

    private Guid ActorId => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
        ? id : throw new UnauthorizedAccessException("Authenticated account ID is missing.");
}
