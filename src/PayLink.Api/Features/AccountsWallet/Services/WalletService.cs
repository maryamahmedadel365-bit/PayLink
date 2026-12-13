using System.Data;
using Microsoft.EntityFrameworkCore;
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

    // ==========================================
    // 1. Get Wallet Balance
    // ==========================================

    public async Task<WalletBalanceResponse> GetBalanceAsync(
        Guid walletId)
    {
        var wallet = await _wallets.GetByIdAsync(walletId)
            ?? throw new KeyNotFoundException(
                "Wallet not found.");

        var balance = await _wallets.GetBalanceAsync(walletId);

        return new WalletBalanceResponse(
            wallet.Id,
            balance.Available,
            balance.Held,
            wallet.Currency);
    }

    // ==========================================
    // 2. Top Up Wallet
    // ==========================================

    public async Task TopUpAsync(
        Guid walletId,
        decimal amount,
        TopUpSource source,
        Guid referenceId,
        Guid actorId)
    {
        // Validate input

        ValidateAmount(amount);

        if (referenceId == Guid.Empty)
        {
            throw new ArgumentException(
                "Reference ID is required.");
        }

        if (!Enum.IsDefined(source))
        {
            throw new ArgumentException(
                "Invalid top-up source.");
        }

        // Start database transaction

        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted);

        // Lock wallet to prevent concurrent conflicts

        var wallet = await _wallets.LockWalletAsync(walletId);

        // Validate actor

        var actor = await _accounts.GetByIdAsync(actorId)
            ?? throw new UnauthorizedAccessException(
                "Invalid account.");

        // Validate wallet owner

        var owner = await _accounts.GetByIdAsync(
            wallet.AccountId);

        if (owner is not Customer && owner is not Agent)
        {
            throw new InvalidOperationException(
                "Invalid wallet owner.");
        }

        // Validate card top-up permissions

        if (source == TopUpSource.Card &&
            wallet.AccountId != actorId)
        {
            throw new UnauthorizedAccessException(
                "You can only top up your own wallet.");
        }

        // Validate agent cash permissions

        if (source == TopUpSource.AgentCash &&
            (actor is not Agent || owner is not Customer))
        {
            throw new UnauthorizedAccessException(
                "Agent cash requires an agent and a customer.");
        }

        // Check for duplicate top-up requests

        var existing = await _wallets.GetTopUpAsync(
            referenceId);

        if (existing != null)
        {
            if (existing.WalletId != walletId ||
                existing.Amount != amount ||
                existing.Source != source)
            {
                throw new InvalidOperationException(
                    "Reference ID already used.");
            }

            await transaction.CommitAsync();

            return;
        }

        // Create top-up record

        var topUp = new TopUp
        {
            Id = referenceId,
            WalletId = walletId,
            Amount = amount,
            Source = source
        };

        _wallets.AddTopUp(topUp);

        // Create ledger entry

        _wallets.AddLedgerEntry(new LedgerEntry
        {
            WalletId = walletId,
            ReferenceId = referenceId,
            Type = LedgerEntryType.TopUp,
            Bucket = BalanceBucket.Available,
            Amount = amount,
            Reason = "Wallet top-up"
        });

        // Create audit log

        _wallets.AddAuditLog(new AuditLog
        {
            ActorId = actorId,
            Action = "TopUp",
            EntityType = "TopUp",
            EntityId = referenceId,
            Reason = "Wallet top-up",
            Details = $"Amount: {amount:F2} EGP"
        });

        // Save all changes

        await _db.SaveChangesAsync();

        // Commit transaction

        await transaction.CommitAsync();
    }

    // ==========================================
    // 3. Get Transaction History
    // ==========================================

    public async Task<List<LedgerEntry>> GetHistoryAsync(
        Guid walletId)
    {
        var wallet = await _wallets.GetByIdAsync(walletId)
            ?? throw new KeyNotFoundException(
                "Wallet not found.");

        return await _wallets.GetHistoryAsync(wallet.Id);
    }

    // ==========================================
    // 4. Validate Monetary Amount
    // ==========================================

    private static void ValidateAmount(decimal amount)
    {
        if (amount <= 0m ||
            amount > 9999999999999999.99m ||
            amount != decimal.Round(amount, 2))
        {
            throw new ArgumentOutOfRangeException(
                nameof(amount),
                "Invalid monetary amount.");
        }
    }
}