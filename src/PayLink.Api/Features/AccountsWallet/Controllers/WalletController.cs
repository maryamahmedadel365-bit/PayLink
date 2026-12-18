using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PayLink.Api.Features.AccountsWallet.DTOs;
using PayLink.Api.Features.AccountsWallet.Interfaces;
using PayLink.Api.Infrastructure.Web;

namespace PayLink.Api.Features.AccountsWallet.Controllers;

[ApiController]
[Authorize]
[Route("api/wallets")]
public class WalletController : ControllerBase
{
    private readonly IWalletService _wallets;
    private readonly IAccountService _accounts;

    public WalletController(
        IWalletService wallets,
        IAccountService accounts)
    {
        _wallets = wallets;
        _accounts = accounts;
    }

    // Read the actor ID from the authenticated token, not a request header.
    private Guid ActorId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            && id != Guid.Empty
            ? id
            : throw new UnauthorizedAccessException("Invalid account identity.");

    // 1. Get wallet balance (owner or staff)
    [HttpGet("{id:guid}/balance")]
    public async Task<IActionResult> GetBalance(Guid id)
    {
        await EnsureWalletAccessAsync(id, ActorId);

        var balance = await _wallets.GetBalanceAsync(id);
        return Ok(balance);
    }

    // 2. Top up wallet (card or agent cash, validated by the service)
    [Authorize(Roles = "Customer,Agent")]
    [HttpPost("{id:guid}/topup")]
    public async Task<IActionResult> TopUp(
        Guid id, [FromBody] TopUpRequest request)
    {
        await _wallets.TopUpAsync(
            id,
            request.Amount,
            request.Source,
            request.ReferenceId,
            ActorId,
            request.CardNumber);

        // Do not expose a customer's full balance to a cash top-up agent.
        var actor = await _accounts.GetAccountAsync(ActorId);
        if (actor?.WalletId != id)
        {
            return Ok(new
            {
                walletId = id,
                referenceId = request.ReferenceId,
                message = "Top-up successful."
            });
        }

        var balance = await _wallets.GetBalanceAsync(id);
        return Ok(balance);
    }

    // 3. Get transaction history (owner or staff)
    [HttpGet("{id:guid}/transactions")]
    public async Task<IActionResult> GetTransactions(Guid id)
    {
        await EnsureWalletAccessAsync(id, ActorId);

        var transactions = await _wallets.GetHistoryAsync(id);
        return Ok(transactions);
    }

    // 4. Check wallet ownership or staff access
    private async Task EnsureWalletAccessAsync(Guid walletId, Guid actorId)
    {
        var actor = await _accounts.GetAccountAsync(actorId);

        if (actor == null)
        {
            throw new UnauthorizedAccessException("Invalid account.");
        }

        if (actor.AccountType != "Staff" && actor.WalletId != walletId)
        {
            throw new UnauthorizedAccessException("You cannot access this wallet.");
        }
    }
}
