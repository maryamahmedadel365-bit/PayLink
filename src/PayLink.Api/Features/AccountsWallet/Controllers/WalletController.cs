using Microsoft.AspNetCore.Mvc;
using PayLink.Api.Features.AccountsWallet.DTOs;
using PayLink.Api.Features.AccountsWallet.Interfaces;

namespace PayLink.Api.Features.AccountsWallet.Controllers;

[ApiController]
[LocalDemo]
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

    // 1. Get Wallet Balance

    [HttpGet("{id:guid}/balance")]
    public async Task<IActionResult> GetBalance(
        Guid id,
        [FromHeader(Name = "X-Actor-Id")] Guid actorId)
    {
        await EnsureWalletAccessAsync(id, actorId);

        var balance = await _wallets.GetBalanceAsync(id);

        return Ok(balance);
    }

    // 2. Top Up Wallet

    [HttpPost("{id:guid}/topup")]
    public async Task<IActionResult> TopUp(
        Guid id,
        [FromHeader(Name = "X-Actor-Id")] Guid actorId,
        [FromBody] TopUpRequest request)
    {
        await _wallets.TopUpAsync(
            id,
            request.Amount,
            request.Source,
            request.ReferenceId,
            actorId);

        var balance = await _wallets.GetBalanceAsync(id);

        return Ok(balance);
    }

    // 3. Get Transaction History

    [HttpGet("{id:guid}/transactions")]
    public async Task<IActionResult> GetTransactions(
        Guid id,
        [FromHeader(Name = "X-Actor-Id")] Guid actorId)
    {
        await EnsureWalletAccessAsync(id, actorId);

        var transactions = await _wallets.GetHistoryAsync(id);

        return Ok(transactions);
    }

    // 4. Check wallet access

    private async Task EnsureWalletAccessAsync(
        Guid walletId,
        Guid actorId)
    {
        var actor = await _accounts.GetAccountAsync(actorId);

        if (actor == null)
        {
            throw new UnauthorizedAccessException(
                "Invalid account.");
        }

        if (actor.AccountType != "Staff" &&
            actor.WalletId != walletId)
        {
            throw new UnauthorizedAccessException(
                "You cannot access this wallet.");
        }
    }
}