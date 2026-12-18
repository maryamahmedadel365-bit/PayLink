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
        Guid actorId,
        string? cardNumber = null);

    Task<List<LedgerEntry>> GetHistoryAsync(
        Guid walletId);

    Task<bool> ReserveAsync(
        Guid walletId,
        decimal amount,
        Guid paymentId,
        Guid actorId);

    Task CaptureAsync(
        Guid paymentId,
        Guid actorId);

    Task ReleaseAsync(
        Guid paymentId,
        Guid actorId);
    Task CreditRefundAsync(Guid walletId, decimal amount, Guid refundRequestId,
        Guid paymentId, Guid actorId, CancellationToken cancellationToken = default);
    Task<CommissionCreditOutcome> CreditCommissionAsync(
        Guid agentWalletId,
        Guid agentId,
        decimal amount,
        Guid paymentId,
        Guid actorId,
        CancellationToken cancellationToken = default);
}
