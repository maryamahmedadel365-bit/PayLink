using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PayLink.Api.Features.AccountsWallet.DTOs;
using PayLink.Api.Features.AccountsWallet.Interfaces;
using PayLink.Api.Infrastructure.Web;

namespace PayLink.Api.Features.AccountsWallet.Controllers;

[ApiController]
[LocalDemo]
[Authorize]
[Route("api/accounts")]
public class AccountsController : ControllerBase
{
    private readonly IAccountService _accounts;

    public AccountsController(IAccountService accounts)
    {
        _accounts = accounts;
    }

    // Read the actor ID from the authenticated token, not a request header.
    private Guid ActorId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            && id != Guid.Empty
            ? id
            : throw new UnauthorizedAccessException("Invalid account identity.");

    // 1. Register customer
    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        var account = await _accounts.RegisterAsync(request);

        return CreatedAtAction(
            nameof(GetAccount), new { id = account.Id }, account);
    }

    // 2. Register agent (admin only)
    [Authorize(Roles = "Admin")]
    [HttpPost("agents")]
    public async Task<IActionResult> RegisterAgent(
        [FromBody] RegisterAgentRequest request)
    {
        var account = await _accounts.RegisterAgentAsync(request, ActorId);

        return CreatedAtAction(
            nameof(GetAccount), new { id = account.Id }, account);
    }

    // 3. Get account (owner or staff)
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetAccount(Guid id)
    {
        var actor = await _accounts.GetAccountAsync(ActorId);

        if (actor == null ||
            (actor.Id != id && actor.AccountType != "Staff"))
        {
            return StatusCode(403, new { message = "Access denied." });
        }

        var account = await _accounts.GetAccountAsync(id);

        if (account == null)
        {
            return NotFound(new { message = "Account not found." });
        }

        return Ok(account);
    }

    // 4. Verify customer (admin or support)
    [Authorize(Roles = "Admin,Support")]
    [HttpPatch("{id:guid}/verify")]
    public async Task<IActionResult> Verify(Guid id)
    {
        var account = await _accounts.VerifyAsync(id, ActorId);
        return Ok(account);
    }

    // 5. Block customer (admin or support)
    [Authorize(Roles = "Admin,Support")]
    [HttpPatch("{id:guid}/block")]
    public async Task<IActionResult> Block(
        Guid id, [FromBody] BlockAccountRequest request)
    {
        var account = await _accounts.BlockAsync(id, ActorId, request);
        return Ok(account);
    }

    // 6. Unblock customer (admin or support)
    [Authorize(Roles = "Admin,Support")]
    [HttpPatch("{id:guid}/unblock")]
    public async Task<IActionResult> Unblock(Guid id)
    {
        var account = await _accounts.UnblockAsync(id, ActorId);
        return Ok(account);
    }
}
