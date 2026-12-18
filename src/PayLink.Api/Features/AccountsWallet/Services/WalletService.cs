using System.Data;
using Microsoft.EntityFrameworkCore;
using PayLink.Api.Features.AccountsWallet.DTOs;
using PayLink.Api.Features.AccountsWallet.Enums;
using PayLink.Api.Features.AccountsWallet.Interfaces;
using PayLink.Api.Features.AccountsWallet.Models;
using PayLink.Api.Infrastructure.Persistence;
using PayLink.Api.Features.Payments.Enums;
using PayLink.Api.Features.Payments.Models;
using Microsoft.Extensions.Options;
using PayLink.Api.Features.Payments.Fraud;

namespace PayLink.Api.Features.AccountsWallet.Services;

public class WalletService : IWalletService
{
    private readonly IWalletRepository _wallets;
    private readonly IAccountRepository _accounts;
    private readonly PayLinkDbContext _db;
    private readonly PaymentFraudOptions _fraudOptions;
    private readonly ICardAuthorizationService _cardAuthorization;

    public WalletService(
        IWalletRepository wallets,
        IAccountRepository accounts,
        PayLinkDbContext db,
        IOptions<PaymentFraudOptions>? fraudOptions = null,
        ICardAuthorizationService? cardAuthorization = null)
    {
        _wallets = wallets;
        _accounts = accounts;
        _db = db;
        _fraudOptions = fraudOptions?.Value ?? new PaymentFraudOptions();
        _cardAuthorization = cardAuthorization ?? new SimulatedCardAuthorizationService();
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
        Guid actorId,
        string? cardNumber = null)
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

        if (source == TopUpSource.Card)
        {
            var authorization = await _cardAuthorization.AuthorizeAsync(amount, cardNumber, CancellationToken.None);
            if (!authorization.Approved)
                throw new InvalidOperationException(authorization.Reason ?? "The card was declined.");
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
    public async Task<bool> ReserveAsync(
    Guid walletId,
    decimal amount,
    Guid paymentId,
    Guid actorId)
    {
        ValidateAmount(amount);

        if (paymentId == Guid.Empty)
        {
            throw new ArgumentException(
                "Payment ID is required.");
        }

        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted);

        // Lock the wallet

        var wallet = await _wallets.LockWalletAsync(walletId);

        await EnsureActorExistsAsync(actorId);

        var payment = await _db.Payments.SingleOrDefaultAsync(p => p.Id == paymentId);
        if (payment is not null)
        {
            var customer = await _db.Customers.AsNoTracking()
                .SingleAsync(c => c.Id == payment.CustomerId);
            var dailyLimit = customer.VerificationLevel == AccountsWallet.Enums.VerificationLevel.Verified
                ? _fraudOptions.VerifiedDailyLimitEgp
                : _fraudOptions.BasicDailyLimitEgp;
            var start = payment.CreatedAt.Date;
            var used = await _db.Payments
                .Where(p => p.CustomerId == payment.CustomerId && p.Id != payment.Id &&
                    p.CreatedAt >= start &&
                    (p.Status == PaymentStatus.Completed || p.Status == PaymentStatus.FundsHeld ||
                     p.Status == PaymentStatus.SentToBiller || p.Status == PaymentStatus.Unknown))
                .SumAsync(p => (decimal?)p.Amount) ?? 0m;
            if (used + payment.Amount > dailyLimit)
            {
                payment.TransitionTo(PaymentStatus.Rejected,
                    $"Daily payment limit of {dailyLimit:N2} EGP would be exceeded.");
                _db.PaymentTransitions.Add(new PaymentTransition(payment.Id,
                    PaymentStatus.Initiated, PaymentStatus.Rejected, "DailyLimitExceeded"));
                await _db.SaveChangesAsync();
                await transaction.CommitAsync();
                return false;
            }
        }

        // Check duplicate reservation

        var existing = await _wallets.GetHoldAsync(paymentId);

        if (existing != null)
        {
            await _db.Entry(existing).ReloadAsync();

            if (existing.WalletId != walletId ||
                existing.Amount != amount)
            {
                throw new InvalidOperationException(
                    "Payment reference already used.");
            }

            if (existing.Status != HoldStatus.Active)
            {
                throw new InvalidOperationException(
                    "Payment hold has already been finalized.");
            }

            await transaction.CommitAsync();

            return true;
        }

        // Check available balance

        var balance = await _wallets.GetBalanceAsync(walletId);

        if (balance.Available < amount)
        {
            await transaction.RollbackAsync();

            return false;
        }

        // Create the hold

        var hold = new Hold
        {
            WalletId = wallet.Id,
            PaymentId = paymentId,
            Amount = amount
        };

        _wallets.AddHold(hold);

        // Deduct from available balance

        _wallets.AddLedgerEntry(new LedgerEntry
        {
            WalletId = walletId,
            PaymentId = paymentId,
            ReferenceId = paymentId,
            Type = LedgerEntryType.Hold,
            Bucket = BalanceBucket.Available,
            Amount = -amount,
            Reason = "Payment funds reserved"
        });

        // Add to held balance

        _wallets.AddLedgerEntry(new LedgerEntry
        {
            WalletId = walletId,
            PaymentId = paymentId,
            ReferenceId = paymentId,
            Type = LedgerEntryType.Hold,
            Bucket = BalanceBucket.Held,
            Amount = amount,
            Reason = "Payment funds reserved"
        });

        // Record audit log

        AddWalletAudit(
            actorId,
            paymentId,
            "Reserve",
            amount);

        await _db.SaveChangesAsync();

        await transaction.CommitAsync();

        return true;
    }
    public Task CaptureAsync(
        Guid paymentId,
        Guid actorId)
    {
        return FinalizeHoldAsync(
            paymentId,
            actorId,
            capture: true);
    }
    public Task ReleaseAsync(
        Guid paymentId,
        Guid actorId)
    {
        return FinalizeHoldAsync(
            paymentId,
            actorId,
            capture: false);
    }
    private async Task FinalizeHoldAsync(
        Guid paymentId,
        Guid actorId,
        bool capture)
    {
        if (paymentId == Guid.Empty)
        {
            throw new ArgumentException(
                "Payment ID is required.");
        }

        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted);

        // Find the wallet associated with the hold

        var hold = await _wallets.GetHoldAsync(paymentId)
            ?? throw new KeyNotFoundException(
                "Payment hold not found.");

        // Lock wallet before changing financial records

        await _wallets.LockWalletAsync(hold.WalletId);

        // Reload the hold after acquiring the lock

        await _db.Entry(hold).ReloadAsync();

        await EnsureActorExistsAsync(actorId);

        var targetStatus = capture
            ? HoldStatus.Captured
            : HoldStatus.Released;

        // Idempotency: do not repeat completed actions

        if (hold.Status == targetStatus)
        {
            await transaction.CommitAsync();

            return;
        }

        // Prevent invalid state transitions

        if (hold.Status != HoldStatus.Active)
        {
            throw new InvalidOperationException(
                "Only active holds can be finalized.");
        }

        // Verify held balance

        var balance = await _wallets
            .GetBalanceAsync(hold.WalletId);

        if (balance.Held < hold.Amount)
        {
            throw new InvalidOperationException(
                "Insufficient held balance.");
        }

        var entryType = capture
            ? LedgerEntryType.Capture
            : LedgerEntryType.Release;

        // Remove amount from held balance

        _wallets.AddLedgerEntry(new LedgerEntry
        {
            WalletId = hold.WalletId,
            PaymentId = paymentId,
            ReferenceId = paymentId,
            Type = entryType,
            Bucket = BalanceBucket.Held,
            Amount = -hold.Amount,
            Reason = capture
                ? "Payment completed"
                : "Payment funds released"
        });

        if (capture)
        {
            // Successful payment

            hold.Capture();
        }
        else
        {
            // Failed payment: restore available balance

            _wallets.AddLedgerEntry(new LedgerEntry
            {
                WalletId = hold.WalletId,
                PaymentId = paymentId,
                ReferenceId = paymentId,
                Type = LedgerEntryType.Release,
                Bucket = BalanceBucket.Available,
                Amount = hold.Amount,
                Reason = "Payment funds returned"
            });

            hold.Release();
        }

        AddWalletAudit(
            actorId,
            paymentId,
            capture ? "Capture" : "Release",
            hold.Amount);

        await _db.SaveChangesAsync();

        await transaction.CommitAsync();
    }
    private async Task EnsureActorExistsAsync(Guid actorId)
    {
        if (actorId == Guid.Empty ||
            await _accounts.GetByIdAsync(actorId) == null)
        {
            throw new UnauthorizedAccessException(
                "Invalid actor account.");
        }
    }
    private void AddWalletAudit(
        Guid actorId,
        Guid paymentId,
        string action,
        decimal amount)
    {
        _wallets.AddAuditLog(new AuditLog
        {
            ActorId = actorId,
            Action = action,
            EntityType = "Payment",
            EntityId = paymentId,
            Reason = $"Wallet {action} operation",
            Details = $"Amount: {amount:F2} EGP"
        });
    }
    public async Task<CommissionCreditOutcome> CreditCommissionAsync(
        Guid agentWalletId,
        Guid agentId,
        decimal amount,
        Guid paymentId,
        Guid actorId,
        CancellationToken cancellationToken = default)
    {
        // 1. Validate input

        ValidateAmount(amount);

        if (paymentId == Guid.Empty)
        {
            throw new ArgumentException(
                "Payment ID is required.");
        }

        if (agentId == Guid.Empty)
        {
            throw new ArgumentException(
                "Agent ID is required.",
                nameof(agentId));
        }

        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

        // 2. Find the payment hold

        var hold = await _wallets.GetHoldAsync(paymentId)
            ?? throw new KeyNotFoundException(
                "Payment hold not found.");

        // 3. Lock both wallets in a consistent order

        var walletIds = new[]
        {
        hold.WalletId,
        agentWalletId
    }
        .Distinct()
        .OrderBy(id => id);

        foreach (var walletId in walletIds)
        {
            await _wallets.LockWalletAsync(walletId);
        }

        // 4. Reload the latest hold status

        await _db.Entry(hold).ReloadAsync();

        if (hold.Status != HoldStatus.Captured)
        {
            throw new InvalidOperationException(
                "Commission requires a captured payment.");
        }

        // 5. Validate actor

        await EnsureActorExistsAsync(actorId);

        // 6. Validate agent wallet

        var agentWallet = await _wallets
            .GetByIdAsync(agentWalletId)
            ?? throw new KeyNotFoundException(
                "Agent wallet not found.");

        var agent = await _accounts
            .GetAgentAsync(agentWallet.AccountId);

        if (agent == null || agent.Id != agentId)
        {
            throw new InvalidOperationException(
                "Agent wallet does not belong to the payment agent.");
        }

        // 7. Prevent duplicate commission

        var existing = await _wallets
            .GetCommissionAsync(paymentId);

        if (existing != null)
        {
            if (existing.WalletId != agentWalletId ||
                existing.Amount != amount)
            {
                throw new InvalidOperationException(
                    "Commission already credited with different details.");
            }

            await transaction.CommitAsync();

            return CommissionCreditOutcome.AlreadyCredited;
        }

        // 8. Credit agent wallet

        _wallets.AddLedgerEntry(new LedgerEntry
        {
            WalletId = agentWalletId,
            PaymentId = paymentId,
            ReferenceId = paymentId,
            Type = LedgerEntryType.Commission,
            Bucket = BalanceBucket.Available,
            Amount = amount,
            Reason = "Agent payment commission"
        });

        // 9. Create audit record

        AddWalletAudit(
            actorId,
            paymentId,
            "CreditCommission",
            amount);

        // 10. Save and commit

        await _db.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return CommissionCreditOutcome.Credited;
    }

    public async Task CreditRefundAsync(Guid walletId, decimal amount, Guid refundRequestId,
        Guid paymentId, Guid actorId, CancellationToken cancellationToken = default)
    {
        ValidateAmount(amount);
        await using var transaction = await _db.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted, cancellationToken);
        await _wallets.LockWalletAsync(walletId);
        await EnsureActorExistsAsync(actorId);
        var duplicate = await _db.LedgerEntries.AnyAsync(
            x => x.ReferenceId == refundRequestId &&
                x.Type == LedgerEntryType.Refund &&
                x.Bucket == BalanceBucket.Available,
            cancellationToken);
        if (!duplicate)
        {
            _wallets.AddLedgerEntry(new LedgerEntry
            {
                WalletId = walletId,
                PaymentId = paymentId,
                ReferenceId = refundRequestId,
                Type = LedgerEntryType.Refund,
                Bucket = BalanceBucket.Available,
                Amount = amount,
                Reason = "Approved completed-payment refund"
            });
            _wallets.AddAuditLog(new AuditLog
            {
                ActorId = actorId,
                Action = "RefundCredit",
                EntityType = "RefundRequest",
                EntityId = refundRequestId,
                Reason = "Support approved completed-payment refund",
                Details = $"Payment: {paymentId}; Amount: {amount:F2} EGP"
            });
            await _db.SaveChangesAsync(cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
    }
}
