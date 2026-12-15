
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PayLink.Api.Features.AccountsWallet.DTOs;
using PayLink.Api.Features.AccountsWallet.Enums;
using PayLink.Api.Features.AccountsWallet.Interfaces;
using PayLink.Api.Features.AccountsWallet.Models;
using PayLink.Api.Features.Payments.Contracts;
using PayLink.Api.Features.Payments.DTOs;
using PayLink.Api.Features.Payments.Enums;
using PayLink.Api.Features.Payments.Fraud;
using PayLink.Api.Features.Payments.Services;
using PayLink.Api.Infrastructure.Messaging;
using PayLink.Api.Infrastructure.Messaging.Events;
using PayLink.Api.Infrastructure.Persistence;
using Npgsql;

namespace PayLink.Tests.Payments;

public class PaymentOrchestratorTests
{
    [Fact]
    public async Task DuplicateRequest_ReturnsOriginalPayment_AndCallsBillerOnce()
    {
        await using var db = CreateDb();
        var (customerId, walletId) = await CreateWalletAsync(db);

        var biller = new FakeBiller(BillerResultStatus.Confirmed);
        var wallet = new FakeWallet();
        var eventBus = new RecordingEventBus(wallet);
        var service = CreateService(db, customerId, walletId, biller, wallet, eventBus);
        var request = Request(customerId);

        var first = await service.PayAsync(request, customerId, CancellationToken.None);
        var second = await service.PayAsync(request, customerId, CancellationToken.None);

        Assert.Equal(first.Id, second.Id);
        Assert.Equal(PaymentStatus.Completed, second.Status);
        Assert.Equal(1, biller.PayCalls);
        Assert.Equal(1, wallet.ReserveCalls);
        Assert.Single(eventBus.CompletedEvents);
    }

    [Fact]
    public async Task BillerTimeout_MovesPaymentToUnknown_AndKeepsFundsHeld()
    {
        await using var db = CreateDb();
        var (customerId, walletId) = await CreateWalletAsync(db);

        var biller = new FakeBiller(BillerResultStatus.Timeout);
        var wallet = new FakeWallet();
        var eventBus = new RecordingEventBus(wallet);
        var service = CreateService(db, customerId, walletId, biller, wallet, eventBus);

        var result = await service.PayAsync(
            Request(customerId), customerId, CancellationToken.None);

        Assert.Equal(PaymentStatus.Unknown, result.Status);
        Assert.Equal(0, wallet.ReleaseCalls);
        Assert.Equal(0, wallet.CaptureCalls);
        Assert.Single(db.UnknownPaymentRetries);
        Assert.Empty(eventBus.CompletedEvents);
        var retriesForPayment = db.UnknownPaymentRetries
            .Where(r => r.PaymentId == result.Id)
            .ToList();

        Assert.Single(retriesForPayment);
    }

    [Fact]
    public async Task BillerRefusal_ReleasesHold_AndMarksPaymentRefunded()
    {
        await using var db = CreateDb();
        var (customerId, walletId) = await CreateWalletAsync(db);

        var biller = new FakeBiller(BillerResultStatus.Refused);
        var wallet = new FakeWallet();
        var eventBus = new RecordingEventBus(wallet);
        var service = CreateService(db, customerId, walletId, biller, wallet, eventBus);

        var result = await service.PayAsync(
            Request(customerId), customerId, CancellationToken.None);

        Assert.Equal(PaymentStatus.Refunded, result.Status);
        Assert.Equal(1, wallet.ReleaseCalls);
        Assert.Single(db.Refunds);
        Assert.Empty(eventBus.CompletedEvents);
    }

    [Fact]
    public async Task Completed_agent_payment_publishes_trusted_agent_wallet_data_after_capture()
    {
        await using var db = CreateDb();
        var customerId = Guid.NewGuid();
        var agentId = Guid.NewGuid();
        var agentWalletId = Guid.NewGuid();
        var wallet = new FakeWallet();
        var eventBus = new RecordingEventBus(wallet);
        var service = CreateService(
            db,
            customerId,
            Guid.NewGuid(),
            new FakeBiller(BillerResultStatus.Confirmed),
            wallet,
            eventBus,
            new AccountResponse(
                agentId,
                "Test Agent",
                "agent@test.local",
                "01000000002",
                "Agent",
                agentWalletId,
                VerificationLevel.Basic,
                AccountStatus.Active,
                null));

        var result = await service.PayAsync(
            Request(customerId, agentId, "agent-payment-key"),
            agentId,
            CancellationToken.None);

        var completed = Assert.Single(eventBus.CompletedEvents);
        Assert.Equal(PaymentStatus.Completed, result.Status);
        Assert.Equal(agentId, completed.AgentId);
        Assert.Equal(agentWalletId, completed.AgentWalletId);
        Assert.Equal(2.50m, completed.ServiceFee);
        Assert.True(wallet.CaptureCalls > 0);
        Assert.True(eventBus.CaptureObservedBeforePublish);
        var paymentRefunds = db.Refunds
            .Where(r => r.PaymentId == result.Id)
            .ToList();

        Assert.Single(paymentRefunds);
    }

    private static PayLinkDbContext CreateDb()
    {
        var connectionString =
            Environment.GetEnvironmentVariable("PAYLINK_TEST_CONNECTION");

        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("Test connection string is missing.");

        var connection = new NpgsqlConnectionStringBuilder(connectionString);

        if (connection.Database != "paylink_wallet_test")
            throw new InvalidOperationException("Use the dedicated testing database.");

        var options = new DbContextOptionsBuilder<PayLinkDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new PayLinkDbContext(options);
    }

    private static PaymentRequest Request(
        Guid customerId,
        Guid? agentId = null,
        string idempotencyKey = "idempotency-test-key") =>
        new(customerId, agentId, Guid.NewGuid(), "ELECTROCO", "METER-100", 100m, idempotencyKey);

    private static PaymentOrchestrator CreateService(PayLinkDbContext db, Guid customerId,
        Guid walletId, FakeBiller biller, FakeWallet wallet,
        RecordingEventBus eventBus,
        AccountResponse? agent = null)
    {
        var account = new FakeAccountService(new AccountResponse(customerId, "Test Customer",
            "customer@test.local", "01000000000", "Customer", walletId,
            VerificationLevel.Basic, AccountStatus.Active, null), agent);
        return new PaymentOrchestrator(db, account, wallet, new RefundService(db, wallet), new FakeFeeCalculator(),
            new FakeAdapterFactory(biller), new FraudCheckService(Array.Empty<IFraudRule>()),
            new LoggingPaymentEventPublisher(
                NullLogger<LoggingPaymentEventPublisher>.Instance),
            eventBus,
            Options.Create(new PaymentRetryOptions()),
            NullLogger<PaymentOrchestrator>.Instance);
            }
    private static async Task<(Guid AccountId, Guid WalletId)>
        CreateWalletAsync(PayLinkDbContext db)
    {
        var customer = new Customer
        {
            Name = "Test Customer",
            Email = $"{Guid.NewGuid()}@example.com",
            Phone = "01012345678"
        };

        var wallet = new Wallet
        {
            AccountId = customer.Id
        };

        db.Customers.Add(customer);
        db.Wallets.Add(wallet);

        await db.SaveChangesAsync();

        return (customer.Id, wallet.Id);
    }

    private static PaymentRequest Request(Guid customerId) =>
        new(customerId, null, Guid.NewGuid(), "ELECTROCO", "METER-100",
            100m, $"idempotency-{Guid.NewGuid():N}");

    private static PaymentOrchestrator CreateService(
        PayLinkDbContext db,
        Guid customerId,
        Guid walletId,
        FakeBiller biller,
        FakeWallet wallet)
    {
        var account = new FakeAccountService(
            new AccountResponse(
                customerId,
                "Test Customer",
                "customer@test.local",
                "01000000000",
                "Customer",
                walletId,
                VerificationLevel.Basic,
                AccountStatus.Active,
                null));

        return new PaymentOrchestrator(
            db,
            account,
            wallet,
            new RefundService(db, wallet),
            new FakeFeeCalculator(),
            new FakeAdapterFactory(biller),
            new FraudCheckService(Array.Empty<IFraudRule>()),
            new LoggingPaymentEventPublisher(
                NullLogger<LoggingPaymentEventPublisher>.Instance),
            Options.Create(new PaymentRetryOptions()),
            NullLogger<PaymentOrchestrator>.Instance);
    }

    private sealed class RecordingEventBus : IEventBus
    {
        private readonly FakeWallet _wallet;

        public List<PaymentCompletedEvent> CompletedEvents { get; } = [];
        public bool CaptureObservedBeforePublish { get; private set; }

        public RecordingEventBus(FakeWallet wallet)
        {
            _wallet = wallet;
        }

        public Task PublishAsync<TEvent>(
            TEvent eventMessage,
            CancellationToken cancellationToken = default)
        {
            if (eventMessage is PaymentCompletedEvent completed)
            {
                CompletedEvents.Add(completed);
                CaptureObservedBeforePublish = _wallet.CaptureCalls > 0;
            }

            return Task.CompletedTask;
        }
    }

    private sealed class FakeBiller(BillerResultStatus status) : IBillerAdapter
    {
        public int PayCalls { get; private set; }

        public Task<BillerPaymentResult> PayAsync(
            BillerPaymentCommand command,
            CancellationToken cancellationToken)
        {
            PayCalls++;

            return Task.FromResult(
                new BillerPaymentResult(
                    status,
                    "BILLER-REF-1",
                    status == BillerResultStatus.Refused ? "DECLINED" : null,
                    status == BillerResultStatus.Refused ? "Biller refused" : null));
        }

        public Task<BillerPaymentResult> QueryStatusAsync(
            string paymentReference,
            CancellationToken cancellationToken) =>
            Task.FromResult(new BillerPaymentResult(status));
    }

    private sealed class FakeAdapterFactory(IBillerAdapter adapter)
        : IBillerAdapterFactory
    {
        public IBillerAdapter GetAdapter(string billerCode) => adapter;
    }

    private sealed class FakeFeeCalculator : IFeeCalculator
    {
        public Task<decimal> CalculateAsync(
            Guid serviceId,
            string billerCode,
            decimal amount,
            DateTime at,
            CancellationToken cancellationToken) =>
            Task.FromResult(2.50m);
    }

    private sealed class FakeWallet : IWalletService
    {
        public int ReserveCalls { get; private set; }
        public int CaptureCalls { get; private set; }
        public int ReleaseCalls { get; private set; }
        public Task<WalletBalanceResponse> GetBalanceAsync(Guid walletId) => throw new NotImplementedException();
        public Task TopUpAsync(Guid walletId, decimal amount, TopUpSource source, Guid referenceId, Guid actorId) => throw new NotImplementedException();
        public Task<List<LedgerEntry>> GetHistoryAsync(Guid walletId) => throw new NotImplementedException();
        public Task<bool> ReserveAsync(Guid walletId, decimal amount, Guid paymentId, Guid actorId)
        { ReserveCalls++; return Task.FromResult(true); }
        public Task CaptureAsync(Guid paymentId, Guid actorId) { CaptureCalls++; return Task.CompletedTask; }
        public Task ReleaseAsync(Guid paymentId, Guid actorId) { ReleaseCalls++; return Task.CompletedTask; }
        public Task<CommissionCreditOutcome> CreditCommissionAsync(
    Guid agentWalletId,
    Guid agentId,
    decimal amount,
    Guid paymentId,
    Guid actorId,
    CancellationToken cancellationToken = default)
    => throw new NotImplementedException();
    }

    private sealed class FakeAccountService(
        AccountResponse response,
        AccountResponse? agent) : IAccountService
    {
        public Task<AccountResponse?> GetAccountAsync(Guid accountId) =>
            Task.FromResult<AccountResponse?>(
                accountId == response.Id
                    ? response
                    : agent?.Id == accountId
                        ? agent
                        : null);
        public Task<AccountResponse> RegisterAsync(RegisterRequest request) => throw new NotImplementedException();
        public Task<AccountResponse> RegisterAgentAsync(RegisterAgentRequest request, Guid actorId) => throw new NotImplementedException();
        public Task<AccountResponse> VerifyAsync(Guid customerId, Guid actorId) => throw new NotImplementedException();
        public Task<AccountResponse> BlockAsync(Guid customerId, Guid actorId, BlockAccountRequest request) => throw new NotImplementedException();
        public Task<AccountResponse> UnblockAsync(Guid customerId, Guid actorId) => throw new NotImplementedException();
        public Task<Account?> AuthenticateAsync(LoginRequest request) => throw new NotImplementedException();

        public Task<WalletBalanceResponse> GetBalanceAsync(Guid walletId) =>
            throw new NotImplementedException();

        public Task TopUpAsync(
            Guid walletId, decimal amount, TopUpSource source,
            Guid referenceId, Guid actorId) =>
            throw new NotImplementedException();

        public Task<List<LedgerEntry>> GetHistoryAsync(Guid walletId) =>
            throw new NotImplementedException();

        public Task<bool> ReserveAsync(
            Guid walletId, decimal amount, Guid paymentId, Guid actorId)
        {
            ReserveCalls++;
            return Task.FromResult(true);
        }

        public Task CaptureAsync(Guid paymentId, Guid actorId)
        {
            CaptureCalls++;
            return Task.CompletedTask;
        }

        public Task ReleaseAsync(Guid paymentId, Guid actorId)
        {
            ReleaseCalls++;
            return Task.CompletedTask;
        }

        public Task CreditCommissionAsync(
            Guid agentWalletId, decimal amount, Guid paymentId, Guid actorId) =>
            throw new NotImplementedException();
    }

    private sealed class FakeAccountService(AccountResponse response)
        : IAccountService
    {
        public Task<AccountResponse?> GetAccountAsync(Guid accountId) =>
            Task.FromResult<AccountResponse?>(
                accountId == response.Id ? response : null);

        public Task<AccountResponse> RegisterAsync(RegisterRequest request) =>
            throw new NotImplementedException();

        public Task<AccountResponse> RegisterAgentAsync(
            RegisterAgentRequest request, Guid actorId) =>
            throw new NotImplementedException();

        public Task<AccountResponse> VerifyAsync(Guid customerId, Guid actorId) =>
            throw new NotImplementedException();

        public Task<AccountResponse> BlockAsync(
            Guid customerId, Guid actorId, BlockAccountRequest request) =>
            throw new NotImplementedException();

        public Task<AccountResponse> UnblockAsync(Guid customerId, Guid actorId) =>
            throw new NotImplementedException();

        public Task<Account?> AuthenticateAsync(LoginRequest request) =>
            throw new NotImplementedException();
    }
}
