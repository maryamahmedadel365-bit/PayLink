using Microsoft.AspNetCore.Mvc;
using PayLink.Api.Features.AccountsWallet.DTOs;
using PayLink.Api.Features.AccountsWallet.Interfaces;

namespace PayLink.Api.Features.AccountsWallet.Controllers;

[ApiController]
[LocalDemo]
[Route("api/accounts")]
public class AccountsController : ControllerBase
{
    private readonly IAccountService _accounts;

    public AccountsController(IAccountService accounts)
    {
        _accounts = accounts;
    }

    // 1. Register Customer

    [HttpPost("register")]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequest request)
    {
        var account = await _accounts.RegisterAsync(request);

        return CreatedAtAction(
            nameof(GetAccount),
            new { id = account.Id },
            account);
    }

    // 2. Register Agent

    [HttpPost("agents")]
    public async Task<IActionResult> RegisterAgent(
        [FromBody] RegisterAgentRequest request,
        [FromHeader(Name = "X-Actor-Id")] Guid actorId)
    {
        var account = await _accounts.RegisterAgentAsync(
            request,
            actorId);

        return CreatedAtAction(
            nameof(GetAccount),
            new { id = account.Id },
            account);
    }

    // 3. Get Account

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetAccount(
        Guid id,
        [FromHeader(Name = "X-Actor-Id")] Guid actorId)
    {
        var actor = await _accounts.GetAccountAsync(actorId);

        if (actor == null ||
            (actor.Id != id && actor.AccountType != "Staff"))
        {
            return StatusCode(403, new
            {
                message = "Access denied."
            });
        }

        var account = await _accounts.GetAccountAsync(id);

        if (account == null)
        {
            return NotFound(new
            {
                message = "Account not found."
            });
        }

        return Ok(account);
    }

    // 4. Verify Customer

    [HttpPatch("{id:guid}/verify")]
    public async Task<IActionResult> Verify(
        Guid id,
        [FromHeader(Name = "X-Actor-Id")] Guid actorId)
    {
        var account = await _accounts.VerifyAsync(
            id,
            actorId);

        return Ok(account);
    }

    // 5. Block Customer

    [HttpPatch("{id:guid}/block")]
    public async Task<IActionResult> Block(
        Guid id,
        [FromHeader(Name = "X-Actor-Id")] Guid actorId,
        [FromBody] BlockAccountRequest request)
    {
        var account = await _accounts.BlockAsync(
            id,
            actorId,
            request);

        return Ok(account);
    }

    // 6. Unblock Customer

    [HttpPatch("{id:guid}/unblock")]
    public async Task<IActionResult> Unblock(
        Guid id,
        [FromHeader(Name = "X-Actor-Id")] Guid actorId)
    {
        var account = await _accounts.UnblockAsync(
            id,
            actorId);

        return Ok(account);
    }
}