using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using PayLink.Api.Features.BillerCatalog.DTOs;
using PayLink.Api.Features.BillerCatalog.Services;

namespace PayLink.Api.Features.BillerCatalog.Controllers;

[ApiController]
[Route("api/billers")]
public sealed class BillerCatalogController(BillerCatalogService catalog) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct) =>
        Ok(await catalog.ListAsync(ct, User.IsInRole("Admin") || User.IsInRole("Support")));
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var result = await catalog.GetAsync(id, ct, User.IsInRole("Admin") || User.IsInRole("Support"));
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<IActionResult> Add(CreateBillerDto dto, CancellationToken ct)
    {
        if (!TryGetActorId(out var actorId)) return Unauthorized();
        try { var x = await catalog.AddAsync(dto, actorId, ct); return CreatedAtAction(nameof(Get), new { id = x.Id }, x); }
        catch (ArgumentException e) { return BadRequest(new { error = e.Message }); }
        catch (InvalidOperationException e) { return Conflict(new { error = e.Message }); }
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateBillerDto dto, CancellationToken ct)
    {
        if (!TryGetActorId(out var actorId)) return Unauthorized();
        var x = await catalog.UpdateAsync(id, dto, actorId, ct);
        return x is null ? NotFound() : Ok(x);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("{id:guid}/services")]
    public async Task<IActionResult> AddService(Guid id, CreateBillerServiceDto dto, CancellationToken ct)
    {
        if (!TryGetActorId(out var actorId)) return Unauthorized();
        try { var x = await catalog.AddServiceAsync(id, dto, actorId, ct); return x is null ? NotFound() : Ok(x); }
        catch (ArgumentException e) { return BadRequest(new { error = e.Message }); }
        catch (InvalidOperationException e) { return Conflict(new { error = e.Message }); }
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("services/{id:guid}")]
    public async Task<IActionResult> UpdateService(Guid id, UpdateBillerServiceDto dto, CancellationToken ct)
    {
        if (!TryGetActorId(out var actorId)) return Unauthorized();
        try { var x = await catalog.UpdateServiceAsync(id, dto, actorId, ct); return x is null ? NotFound() : Ok(x); }
        catch (ArgumentException e) { return BadRequest(new { error = e.Message }); }
    }

    private bool TryGetActorId(out Guid actorId) =>
        Guid.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out actorId);
}
