using PayLink.Api.Features.AccountsWallet.Enums;
using PayLink.Api.Features.AccountsWallet.Models;

namespace PayLink.Api.Features.AccountsWallet.Interfaces;

public interface IWalletRepository
{
    Task<Wallet?> GetByIdAsync(Guid walletId);

    Task<Wallet?> GetByAccountIdAsync(Guid accountId);

    Task<(decimal Available, decimal Held)>
        GetBalanceAsync(Guid walletId);

    Task<List<LedgerEntry>> GetHistoryAsync(Guid walletId);
    Task<Wallet> LockWalletAsync(Guid walletId);
    Task<Hold?> GetHoldAsync(Guid paymentId);
    Task<LedgerEntry?> GetCommissionAsync(Guid paymentId);
    Task<TopUp?> GetTopUpAsync(Guid topUpId);

    Task<bool> LedgerEntryExistsAsync(
        Guid walletId,
        Guid referenceId,
        LedgerEntryType type,
        BalanceBucket bucket);

    void AddLedgerEntry(LedgerEntry entry);

    void AddHold(Hold hold);

    void AddTopUp(TopUp topUp);

    void AddAuditLog(AuditLog auditLog);
}