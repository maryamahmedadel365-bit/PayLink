using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PayLink.Api.Features.Payments.DTOs;
using PayLink.Api.Features.Payments.Services;

namespace PayLink.Api.Features.Payments.Controllers;

[ApiController]
[Authorize]
[Route("api/payments/inquiries")]
public sealed class BillInquiryController(BillInquiryService inquiries) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] BillInquiryRequest request, CancellationToken ct)
    {
        var actor = GetActorId();
        return Ok(await inquiries.InquireAsync(request, actor, ct));
    }

    private Guid GetActorId() => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
        ? id : throw new UnauthorizedAccessException("Authenticated account ID is missing.");
}
