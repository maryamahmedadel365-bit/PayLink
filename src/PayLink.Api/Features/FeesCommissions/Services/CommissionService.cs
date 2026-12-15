using PayLink.Api.Features.AccountsWallet.Interfaces;
using PayLink.Api.Features.AccountsWallet.Enums;
using PayLink.Api.Features.FeesCommissions.Interfaces;
using PayLink.Api.Features.FeesCommissions.Models;
using PayLink.Api.Infrastructure.Messaging.Events;

namespace PayLink.Api.Features.FeesCommissions.Services;

public sealed class CommissionService : ICommissionService
{
    private const string Currency = "EGP";
    private readonly IWalletService _walletService;
    private readonly ICommissionRepository _commissions;
    private readonly FeeRulesOptions _options;
    private readonly CommissionActorOptions _actorOptions;
    private readonly TimeProvider _timeProvider;

    public CommissionService(
        IWalletService walletService,
        ICommissionRepository commissions,
        FeeRulesOptions options,
        CommissionActorOptions actorOptions,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(walletService);
        ArgumentNullException.ThrowIfNull(commissions);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(actorOptions);
        actorOptions.Validate();

        _walletService = walletService;
        _commissions = commissions;
        _options = options;
        _actorOptions = actorOptions;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public decimal CalculateCommission(decimal serviceFee)
    {
        if (serviceFee < 0m ||
            serviceFee != decimal.Round(serviceFee, 2))
        {
            throw new ArgumentOutOfRangeException(
                nameof(serviceFee),
                "Service fee must be zero or a value with at most two decimals.");
        }

        return decimal.Round(
            serviceFee * _options.AgentCommissionRate,
            2,
            MidpointRounding.AwayFromZero);
    }

    public async Task<CommissionCreditResult> CreditIfEligibleAsync(
        PaymentCompletedEvent payment,
        CancellationToken cancellationToken = default)
    {
        ValidateEvent(payment);

        if (!string.Equals(
                payment.Currency,
                Currency,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Only EGP commission is supported.");
        }

        var hasAgent = payment.AgentId.HasValue;
        var hasAgentWallet = payment.AgentWalletId.HasValue;

        if (hasAgent != hasAgentWallet)
        {
            throw new ArgumentException(
                "Agent and agent wallet must be supplied together.",
                nameof(payment));
        }

        if (!hasAgent)
        {
            return new CommissionCreditResult(
                CommissionCreditStatus.NotEligible,
                0m,
                "Commission is not due because the payment has no agent.");
        }

        var existing = await _commissions
            .GetByPaymentIdAsync(
                payment.PaymentId,
                tracked: true,
                cancellationToken);

        if (existing != null)
        {
            if (existing.AgentWalletId != payment.AgentWalletId!.Value)
            {
                throw new InvalidOperationException(
                    "Commission event does not match the recorded agent wallet.");
            }

            if (existing.Status == CommissionRecordStatus.Credited)
            {
                return new CommissionCreditResult(
                    CommissionCreditStatus.AlreadyCredited,
                    existing.CommissionAmount,
                    "Commission was already credited.");
            }

            if (existing.Status == CommissionRecordStatus.Failed)
            {
                return new CommissionCreditResult(
                    CommissionCreditStatus.Failed,
                    existing.CommissionAmount,
                    "Commission is in a terminal failed state and requires explicit retry.");
            }
        }

        var amount = existing?.CommissionAmount
            ?? CalculateCommission(payment.ServiceFee);

        if (amount == 0m)
        {
            return new CommissionCreditResult(
                CommissionCreditStatus.NotEligible,
                0m,
                "No commission is due for a zero-fee payment.");
        }

        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var record = existing ?? new CommissionRecord
        {
            PaymentId = payment.PaymentId,
            AgentWalletId = payment.AgentWalletId!.Value,
            ActorId = _actorOptions.SystemActorId,
            EventId = payment.EventId,
            PaymentReference = payment.PaymentReference,
            ServiceFee = payment.ServiceFee,
            CommissionAmount = amount,
            Currency = Currency,
            CreatedAtUtc = nowUtc
        };

        if (existing == null)
        {
            var inserted = await _commissions.TryAddPendingAsync(
                record,
                cancellationToken);

            if (!inserted)
            {
                existing = await _commissions.GetByPaymentIdAsync(
                    payment.PaymentId,
                    tracked: true,
                    cancellationToken)
                    ?? throw new InvalidOperationException(
                        "Commission insert conflict could not be resolved.");

                if (existing.AgentWalletId != payment.AgentWalletId!.Value)
                {
                    throw new InvalidOperationException(
                        "Commission event does not match the recorded agent wallet.");
                }

                if (existing.Status == CommissionRecordStatus.Credited)
                {
                    return new CommissionCreditResult(
                        CommissionCreditStatus.AlreadyCredited,
                        existing.CommissionAmount,
                        "Commission was already credited.");
                }

                record = existing;
            }
        }

        var walletOutcome = await _walletService.CreditCommissionAsync(
            record.AgentWalletId,
                payment.AgentId!.Value,
            record.CommissionAmount,
            record.PaymentId,
                record.ActorId,
                cancellationToken);

        record.MarkCredited(_timeProvider.GetUtcNow().UtcDateTime);
        await _commissions.SaveChangesAsync(cancellationToken);

        if (walletOutcome == CommissionCreditOutcome.AlreadyCredited)
        {
            return new CommissionCreditResult(
                CommissionCreditStatus.AlreadyCredited,
                record.CommissionAmount,
                "Commission was already credited.");
        }

        return new CommissionCreditResult(
            CommissionCreditStatus.Credited,
            record.CommissionAmount,
            "Commission credited.");
    }

    private static void ValidateEvent(
        PaymentCompletedEvent payment)
    {
        ArgumentNullException.ThrowIfNull(payment);

        if (payment.EventId == Guid.Empty ||
            payment.PaymentId == Guid.Empty ||
            payment.CustomerId == Guid.Empty ||
            string.IsNullOrWhiteSpace(payment.PaymentReference) ||
            payment.Version != 1)
        {
            throw new ArgumentException(
                "Event, payment, customer, reference, and version are required.",
                nameof(payment));
        }

        if ((payment.AgentId.HasValue && payment.AgentId.Value == Guid.Empty) ||
            (payment.AgentWalletId.HasValue &&
             payment.AgentWalletId.Value == Guid.Empty))
        {
            throw new ArgumentException(
                "Agent identifiers must be valid when supplied.",
                nameof(payment));
        }
    }
}
