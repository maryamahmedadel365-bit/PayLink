using PayLink.Api.Features.AccountsWallet.DTOs;
using PayLink.Api.Features.AccountsWallet.Enums;
using PayLink.Api.Features.AccountsWallet.Interfaces;
using PayLink.Api.Features.AccountsWallet.Models;
using PayLink.Api.Infrastructure.Persistence;

namespace PayLink.Api.Features.AccountsWallet.Services;

public class WalletService : IWalletService
{
    private readonly IWalletRepository _wallets;
    private readonly IAccountRepository _accounts;
    private readonly PayLinkDbContext _db;

    public WalletService(
        IWalletRepository wallets,
        IAccountRepository accounts,
        PayLinkDbContext db)
    {
        _wallets = wallets;
        _accounts = accounts;
        _db = db;
    }

    public Task<WalletBalanceResponse> GetBalanceAsync(
        Guid walletId)
    {
        throw new NotImplementedException();
    }

    public Task TopUpAsync(
        Guid walletId,
        decimal amount,
        TopUpSource source,
        Guid referenceId,
        Guid actorId)
    {
        throw new NotImplementedException();
    }

    public Task<List<LedgerEntry>> GetHistoryAsync(
        Guid walletId)
    {
        throw new NotImplementedException();
    }
}