using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PayLink.Api.Features.FeesCommissions.DTOs;
using PayLink.Api.Features.FeesCommissions.Services;

namespace PayLink.Api.Features.FeesCommissions.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/runtime-settings")]
public sealed class RuntimeSettingsController(RuntimeSettingsService settings) : ControllerBase
{
    [HttpGet]
    public ActionResult<RuntimeSettingsResponse> Get() => Ok(settings.Get());

    [HttpPut]
    public async Task<ActionResult<RuntimeSettingsResponse>> Update(
        RuntimeSettingsUpdateRequest request, CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actorId))
            throw new UnauthorizedAccessException("Authenticated staff account ID is missing.");
        return Ok(await settings.UpdateAsync(request, actorId, ct));
    }
}
