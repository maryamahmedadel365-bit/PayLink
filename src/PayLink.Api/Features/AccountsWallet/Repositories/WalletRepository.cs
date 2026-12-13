using Microsoft.EntityFrameworkCore;
using PayLink.Api.Features.AccountsWallet.Enums;
using PayLink.Api.Features.AccountsWallet.Interfaces;
using PayLink.Api.Features.AccountsWallet.Models;
using PayLink.Api.Infrastructure.Persistence;

namespace PayLink.Api.Features.AccountsWallet.Repositories;

public class WalletRepository : IWalletRepository
{
    private readonly PayLinkDbContext _db;

    public WalletRepository(PayLinkDbContext db)
    {
        _db = db;
    }

    public async Task<Wallet?> GetByIdAsync(Guid walletId)
    {
        return await _db.Wallets
            .FirstOrDefaultAsync(w => w.Id == walletId);
    }

    public async Task<Wallet?> GetByAccountIdAsync(Guid accountId)
    {
        return await _db.Wallets
            .FirstOrDefaultAsync(w => w.AccountId == accountId);
    }

    public async Task<(decimal Available, decimal Held)>
        GetBalanceAsync(Guid walletId)
    {
        var result = await _db.LedgerEntries
            .Where(e => e.WalletId == walletId)
            .GroupBy(e => e.WalletId)
            .Select(g => new
            {
                Available = g.Sum(e =>
                    e.Bucket == BalanceBucket.Available
                    ? e.Amount : 0m),

                Held = g.Sum(e =>
                    e.Bucket == BalanceBucket.Held
                    ? e.Amount : 0m)
            })
            .FirstOrDefaultAsync();

        return result == null
            ? (0m, 0m)
            : (result.Available, result.Held);
    }

    public async Task<List<LedgerEntry>>
        GetHistoryAsync(Guid walletId)
    {
        return await _db.LedgerEntries
            .AsNoTracking()
            .Where(e => e.WalletId == walletId)
            .OrderByDescending(e => e.CreatedAt)
            .ToListAsync();
    }

    public async Task<Hold?> GetHoldAsync(Guid paymentId)
    {
        return await _db.Holds
            .FirstOrDefaultAsync(h => h.PaymentId == paymentId);
    }

    public async Task<TopUp?> GetTopUpAsync(Guid topUpId)
    {
        return await _db.TopUps
            .FirstOrDefaultAsync(t => t.Id == topUpId);
    }

    public async Task<bool> LedgerEntryExistsAsync(
        Guid walletId,
        Guid referenceId,
        LedgerEntryType type,
        BalanceBucket bucket)
    {
        return await _db.LedgerEntries.AnyAsync(e =>
            e.WalletId == walletId &&
            e.ReferenceId == referenceId &&
            e.Type == type &&
            e.Bucket == bucket);
    }

    public void AddLedgerEntry(LedgerEntry entry)
    {
        _db.LedgerEntries.Add(entry);
    }

    public void AddHold(Hold hold)
    {
        _db.Holds.Add(hold);
    }

    public void AddTopUp(TopUp topUp)
    {
        _db.TopUps.Add(topUp);
    }

    public void AddAuditLog(AuditLog auditLog)
    {
        _db.AuditLogs.Add(auditLog);
    }
    public async Task<Wallet> LockWalletAsync(Guid walletId)
    {
        if (_db.Database.CurrentTransaction == null)
        {
            throw new InvalidOperationException(
                "Wallet locking requires a transaction.");
        }

        var wallets = await _db.Wallets
            .FromSqlInterpolated(
                $@"SELECT * FROM ""Wallets""
               WHERE ""Id"" = {walletId}
               FOR UPDATE")
            .AsNoTracking()
            .ToListAsync();

        return wallets.SingleOrDefault()
            ?? throw new KeyNotFoundException(
                "Wallet not found.");
    }
    public async Task<LedgerEntry?> GetCommissionAsync(
        Guid paymentId)
    {
        return await _db.LedgerEntries
            .AsNoTracking()
            .SingleOrDefaultAsync(e =>
                e.PaymentId == paymentId &&
                e.Type == LedgerEntryType.Commission);
    }
}