using PayLink.Api.Features.AccountsWallet.DTOs;
using PayLink.Api.Features.AccountsWallet.Enums;
using PayLink.Api.Features.AccountsWallet.Interfaces;
using PayLink.Api.Features.AccountsWallet.Models;
using PayLink.Api.Features.FeesCommissions.Interfaces;
using PayLink.Api.Features.FeesCommissions.Services;
using PayLink.Api.Features.FeesCommissions.Models;
using PayLink.Api.Infrastructure.Messaging.Events;

namespace PayLink.Tests.FeesCommissions;

public sealed class CommissionServiceTests
{
    private static readonly Guid TestActorId = Guid.NewGuid();

    private static CommissionActorOptions ActorOptions => new()
    {
        SystemActorId = TestActorId
    };

    [Fact]
    public void CalculateCommission_returns_forty_percent()
    {
        var service = new CommissionService(
            new RecordingWalletService(),
            new RecordingCommissionRepository(),
            new FeeRulesOptions(),
            ActorOptions);

        Assert.Equal(1.00m, service.CalculateCommission(2.50m));
    }

    [Fact]
    public void CalculateCommission_uses_the_configured_rate()
    {
        var service = new CommissionService(
            new RecordingWalletService(),
            new RecordingCommissionRepository(),
            new FeeRulesOptions
            {
                AgentCommissionRate = 0.25m
            },
            ActorOptions);

        Assert.Equal(0.63m, service.CalculateCommission(2.50m));
    }

    [Fact]
    public void CalculateCommission_rounds_to_two_decimal_places()
    {
        var service = new CommissionService(
            new RecordingWalletService(),
            new RecordingCommissionRepository(),
            new FeeRulesOptions(),
            ActorOptions);

        Assert.Equal(1.41m, service.CalculateCommission(3.53m));
    }

    [Fact]
    public void CalculateCommission_rejects_negative_service_fee()
    {
        var service = new CommissionService(
            new RecordingWalletService(),
            new RecordingCommissionRepository(),
            new FeeRulesOptions(),
            ActorOptions);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            service.CalculateCommission(-0.01m));
    }

    [Fact]
    public async Task CreditIfEligibleAsync_rejects_an_empty_event_id()
    {
        var service = new CommissionService(
            new RecordingWalletService(),
            new RecordingCommissionRepository(),
            new FeeRulesOptions(),
            ActorOptions);
        var payment = CreateCompletedEvent(
            Guid.NewGuid(),
            Guid.NewGuid(),
            serviceFee: 2.50m) with
        {
            EventId = Guid.Empty
        };

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.CreditIfEligibleAsync(payment));
    }

    [Fact]
    public async Task CreditIfEligibleAsync_credits_completed_egp_payment()
    {
        var wallet = new RecordingWalletService();
        var service = new CommissionService(
            wallet,
            new RecordingCommissionRepository(),
            new FeeRulesOptions(),
            ActorOptions);
        var paymentId = Guid.NewGuid();
        var agentWalletId = Guid.NewGuid();
        var result = await service.CreditIfEligibleAsync(
            CreateCompletedEvent(
                paymentId,
                agentWalletId,
                serviceFee: 2.50m));

        Assert.True(result.Credited);
        Assert.Equal(1.00m, result.Amount);
        Assert.Equal(agentWalletId, wallet.AgentWalletId);
        Assert.Equal(1.00m, wallet.Amount);
        Assert.Equal(paymentId, wallet.PaymentId);
        Assert.Equal(TestActorId, wallet.ActorId);
    }

    [Fact]
    public async Task CreditIfEligibleAsync_does_not_credit_customer_payment()
    {
        var wallet = new RecordingWalletService();
        var service = new CommissionService(
            wallet,
            new RecordingCommissionRepository(),
            new FeeRulesOptions(),
            ActorOptions);

        var result = await service.CreditIfEligibleAsync(
            CreateCompletedEvent(
                Guid.NewGuid(),
                agentWalletId: null,
                serviceFee: 2.50m));

        Assert.False(result.Credited);
        Assert.Null(wallet.AgentWalletId);
    }

    [Fact]
    public async Task CreditIfEligibleAsync_does_not_credit_zero_fee_payment()
    {
        var wallet = new RecordingWalletService();
        var service = new CommissionService(
            wallet,
            new RecordingCommissionRepository(),
            new FeeRulesOptions(),
            ActorOptions);

        var result = await service.CreditIfEligibleAsync(
            CreateCompletedEvent(
                Guid.NewGuid(),
                Guid.NewGuid(),
                serviceFee: 0m));

        Assert.False(result.Credited);
        Assert.Equal(0m, result.Amount);
        Assert.Null(wallet.AgentWalletId);
    }

    [Fact]
    public async Task CreditIfEligibleAsync_rejects_non_egp_currency()
    {
        var service = new CommissionService(
            new RecordingWalletService(),
            new RecordingCommissionRepository(),
            new FeeRulesOptions(),
            ActorOptions);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CreditIfEligibleAsync(
                CreateCompletedEvent(
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                     serviceFee: 2.50m,
                     currency: "USD")));
    }

    [Fact]
    public async Task CreditIfEligibleAsync_rejects_missing_ids()
    {
        var service = new CommissionService(
            new RecordingWalletService(),
            new RecordingCommissionRepository(),
            new FeeRulesOptions(),
            ActorOptions);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.CreditIfEligibleAsync(
                CreateCompletedEvent(
                    Guid.Empty,
                    Guid.NewGuid(),
                     serviceFee: 2.50m)));
    }

    [Fact]
    public async Task CreditIfEligibleAsync_propagates_wallet_failure()
    {
        var wallet = new RecordingWalletService
        {
            Failure = new InvalidOperationException("Wallet failure.")
        };
        var service = new CommissionService(
            wallet,
            new RecordingCommissionRepository(),
            new FeeRulesOptions(),
            ActorOptions);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CreditIfEligibleAsync(
                CreateCompletedEvent(
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                     serviceFee: 2.50m)));
    }

    [Fact]
    public async Task CreditIfEligibleAsync_returns_already_credited_for_duplicate()
    {
        var wallet = new RecordingWalletService();
        var repository = new RecordingCommissionRepository();
        var service = new CommissionService(
            wallet,
            repository,
            new FeeRulesOptions(),
            ActorOptions);
        var payment = CreateCompletedEvent(
            Guid.NewGuid(),
            Guid.NewGuid(),
            serviceFee: 2.50m);
        var first = await service.CreditIfEligibleAsync(payment);
        var second = await service.CreditIfEligibleAsync(payment);

        Assert.Equal(CommissionCreditStatus.Credited, first.Status);
        Assert.Equal(CommissionCreditStatus.AlreadyCredited, second.Status);
        Assert.Equal(1, wallet.CreditCallCount);
    }

    [Fact]
    public async Task CreditIfEligibleAsync_does_not_automatically_retry_failed_record()
    {
        var wallet = new RecordingWalletService();
        var repository = new RecordingCommissionRepository();
        var payment = CreateCompletedEvent(
            Guid.NewGuid(),
            Guid.NewGuid(),
            serviceFee: 2.50m);
        var failed = new CommissionRecord
        {
            PaymentId = payment.PaymentId,
            AgentWalletId = payment.AgentWalletId!.Value,
            ActorId = Guid.NewGuid(),
            EventId = payment.EventId,
            PaymentReference = payment.PaymentReference,
            ServiceFee = payment.ServiceFee,
            CommissionAmount = 1.00m,
            Currency = "EGP"
        };
        failed.MarkFailed(DateTime.UtcNow, "terminal failure");
        repository.Seed(failed);

        var service = new CommissionService(
            wallet,
            repository,
            new FeeRulesOptions(),
            ActorOptions);

        var result = await service.CreditIfEligibleAsync(payment);

        Assert.Equal(CommissionCreditStatus.Failed, result.Status);
        Assert.Equal(0, wallet.CreditCallCount);
    }

    private static PaymentCompletedEvent CreateCompletedEvent(
        Guid paymentId,
        Guid? agentWalletId,
        decimal serviceFee,
        string currency = "EGP")
    {
        return new PaymentCompletedEvent(
            EventId: Guid.NewGuid(),
            PaymentId: paymentId,
            PaymentReference: $"PAY-{paymentId:N}",
            CustomerId: Guid.NewGuid(),
            AgentId: agentWalletId.HasValue ? Guid.NewGuid() : null,
            AgentWalletId: agentWalletId,
            ServiceFee: serviceFee,
            Currency: currency,
            OccurredAt: DateTimeOffset.UtcNow,
            Version: 1);
    }

    private sealed class RecordingWalletService : IWalletService
    {
        public Task CreditRefundAsync(Guid walletId, decimal amount, Guid refundRequestId,
            Guid paymentId, Guid actorId, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
        public Guid? AgentWalletId { get; private set; }
        public decimal Amount { get; private set; }
        public Guid PaymentId { get; private set; }
        public Guid ActorId { get; private set; }
        public int CreditCallCount { get; private set; }
        public Exception? Failure { get; init; }

        public Task<CommissionCreditOutcome> CreditCommissionAsync(
            Guid agentWalletId,
            Guid agentId,
            decimal amount,
            Guid paymentId,
            Guid actorId,
            CancellationToken cancellationToken = default)
        {
            if (Failure != null)
            {
                throw Failure;
            }

            CreditCallCount++;
            AgentWalletId = agentWalletId;
            Amount = amount;
            PaymentId = paymentId;
            ActorId = actorId;
            return Task.FromResult(CommissionCreditOutcome.Credited);
        }

        public Task<WalletBalanceResponse> GetBalanceAsync(Guid walletId)
        {
            throw new NotImplementedException();
        }

        public Task TopUpAsync(
            Guid walletId,
            decimal amount,
            TopUpSource source,
            Guid referenceId,
            Guid actorId,
            string? cardNumber = null)
        {
            throw new NotImplementedException();
        }

        public Task<List<LedgerEntry>> GetHistoryAsync(Guid walletId)
        {
            throw new NotImplementedException();
        }

        public Task<bool> ReserveAsync(
            Guid walletId,
            decimal amount,
            Guid paymentId,
            Guid actorId)
        {
            throw new NotImplementedException();
        }

        public Task CaptureAsync(Guid paymentId, Guid actorId)
        {
            throw new NotImplementedException();
        }

        public Task ReleaseAsync(Guid paymentId, Guid actorId)
        {
            throw new NotImplementedException();
        }
    }

    private sealed class RecordingCommissionRepository
        : ICommissionRepository
    {
        private CommissionRecord? _record;

        public Task<CommissionRecord?> GetByPaymentIdAsync(
            Guid paymentId,
            bool tracked = false,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                _record?.PaymentId == paymentId ? _record : null);
        }

        public void Add(CommissionRecord record)
        {
            _record = record;
        }

        public void Seed(CommissionRecord record)
        {
            _record = record;
        }

        public Task<bool> TryAddPendingAsync(
            CommissionRecord record,
            CancellationToken cancellationToken = default)
        {
            if (_record != null)
            {
                return Task.FromResult(false);
            }

            _record = record;
            return Task.FromResult(true);
        }

        public Task SaveChangesAsync(
            CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }
}
