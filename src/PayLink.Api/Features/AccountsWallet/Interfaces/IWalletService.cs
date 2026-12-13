using PayLink.Api.Features.AccountsWallet.DTOs;
using PayLink.Api.Features.AccountsWallet.Enums;
using PayLink.Api.Features.AccountsWallet.Models;

namespace PayLink.Api.Features.AccountsWallet.Interfaces;

public interface IWalletService
{
    Task<WalletBalanceResponse> GetBalanceAsync(
        Guid walletId);

    Task TopUpAsync(
        Guid walletId,
        decimal amount,
        TopUpSource source,
        Guid referenceId,
        Guid actorId);

    Task<List<LedgerEntry>> GetHistoryAsync(
        Guid walletId);
}