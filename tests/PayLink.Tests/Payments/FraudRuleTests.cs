using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using PayLink.Api.Features.AccountsWallet.DTOs;
using PayLink.Api.Features.AccountsWallet.Enums;
using PayLink.Api.Features.AccountsWallet.Models;
using PayLink.Api.Features.Payments.Enums;
using PayLink.Api.Features.Payments.Fraud;
using PayLink.Api.Features.Payments.Models;
using PayLink.Api.Infrastructure.Persistence;

namespace PayLink.Tests.Payments;

public sealed class FraudRuleTests
{
    [Fact]
    public async Task AccountStatusRule_RejectsAnAccountBlockedIntoTheFuture()
    {
        var now = DateTime.UtcNow;
        var account = Account(
            AccountStatus.Blocked,
            now.AddMinutes(5));

        var result = await new AccountStatusRule().CheckAsync(
            Context(account, now),
            CancellationToken.None);

        Assert.False(result.Allowed);
        Assert.Equal("Customer account is blocked.", result.Reason);
    }

    [Fact]
    public async Task AccountStatusRule_AllowsAnExpiredBlock()
    {
        var now = DateTime.UtcNow;
        var result = await new AccountStatusRule().CheckAsync(
            Context(Account(AccountStatus.Blocked, now.AddMinutes(-1)), now),
            CancellationToken.None);

        Assert.True(result.Allowed);
        Assert.Null(result.Reason);
    }

    [Fact]
    public async Task SinglePaymentLimitRule_RejectsAmountsOutsideConfiguredRange()
    {
        var options = Options.Create(new PaymentFraudOptions
        {
            MinimumSinglePaymentEgp = 5m,
            MaximumSinglePaymentEgp = 100m
        });
        var rule = new SinglePaymentLimitRule(options);

        var result = await rule.CheckAsync(
            Context(Account(), DateTime.UtcNow) with { Amount = 101m },
            CancellationToken.None);

        Assert.False(result.Allowed);
        Assert.Contains("between 5.00 and 100.00 EGP", result.Reason);
    }

    [Fact]
    public async Task FraudCheckService_ReturnsTheFirstRejectedRule()
    {
        var service = new FraudCheckService(
        [
            new StubRule(new FraudDecision(false, "first failure")),
            new StubRule(new FraudDecision(false, "second failure"))
        ]);

        var result = await service.CheckAsync(
            Context(Account(), DateTime.UtcNow),
            CancellationToken.None);

        Assert.False(result.Allowed);
        Assert.Equal("first failure", result.Reason);
    }

    [Fact]
    public async Task DailyLimitRule_CountsActiveAndCompletedPaymentsOnly()
    {
        await using var db = CreateDb();
        var customer = NewCustomer();
        var wallet = new Wallet { AccountId = customer.Id };
        db.Customers.Add(customer);
        db.Wallets.Add(wallet);

        var completed = Payment(customer.Id, wallet.Id, 50m);
        completed.TransitionTo(PaymentStatus.FundsHeld);
        completed.TransitionTo(PaymentStatus.SentToBiller);
        completed.TransitionTo(PaymentStatus.Completed);

        var held = Payment(customer.Id, wallet.Id, 50m);
        held.TransitionTo(PaymentStatus.FundsHeld);

        var sent = Payment(customer.Id, wallet.Id, 50m);
        sent.TransitionTo(PaymentStatus.FundsHeld);
        sent.TransitionTo(PaymentStatus.SentToBiller);

        var unknown = Payment(customer.Id, wallet.Id, 50m);
        unknown.TransitionTo(PaymentStatus.FundsHeld);
        unknown.TransitionTo(PaymentStatus.SentToBiller);
        unknown.TransitionTo(PaymentStatus.Unknown);

        var failed = Payment(customer.Id, wallet.Id, 100m);
        failed.TransitionTo(PaymentStatus.FundsHeld);
        failed.TransitionTo(PaymentStatus.SentToBiller);
        failed.TransitionTo(PaymentStatus.Failed);

        var refunded = Payment(customer.Id, wallet.Id, 100m);
        refunded.TransitionTo(PaymentStatus.FundsHeld);
        refunded.TransitionTo(PaymentStatus.SentToBiller);
        refunded.TransitionTo(PaymentStatus.Failed);
        refunded.TransitionTo(PaymentStatus.Refunded);

        var rejected = Payment(customer.Id, wallet.Id, 100m);
        rejected.TransitionTo(PaymentStatus.Rejected);

        db.Payments.AddRange(
            completed,
            held,
            sent,
            unknown,
            failed,
            refunded,
            rejected);
        await db.SaveChangesAsync();

        var rule = new DailyLimitRule(
            db,
            Options.Create(new PaymentFraudOptions
            {
                BasicDailyLimitEgp = 200m
            }));

        var result = await rule.CheckAsync(
            Context(Account(), DateTime.UtcNow, customer.Id),
            CancellationToken.None);

        Assert.False(result.Allowed);
        Assert.Contains("Daily payment limit of 200.00 EGP", result.Reason);
    }

    [Fact]
    public async Task VelocityRule_BlocksTheCustomerAfterTheConfiguredAttemptCount()
    {
        await using var db = CreateDb();
        var customer = NewCustomer();
        var wallet = new Wallet { AccountId = customer.Id };
        db.Customers.Add(customer);
        db.Wallets.Add(wallet);

        for (var i = 0; i < 5; i++)
            db.Payments.Add(Payment(customer.Id, wallet.Id, 10m));

        await db.SaveChangesAsync();

        var now = DateTime.UtcNow;
        var rule = new VelocityRule(
            db,
            Options.Create(new PaymentFraudOptions
            {
                VelocityMaximumPayments = 5,
                VelocityWindowSeconds = 60,
                VelocityBlockMinutes = 10
            }));

        var result = await rule.CheckAsync(
            Context(Account(), now, customer.Id, customer.Id),
            CancellationToken.None);

        Assert.False(result.Allowed);
        Assert.Contains("Velocity limit exceeded", result.Reason);

        var savedCustomer = await db.Customers.SingleAsync(
            item => item.Id == customer.Id);
        Assert.True(savedCustomer.BlockedUntil > now);
        Assert.Contains(
            await db.AuditLogs.Where(log => log.EntityId == customer.Id).ToListAsync(),
            log => log.Action == "VelocityBlock");
    }

    private static FraudContext Context(
        AccountResponse account,
        DateTime now,
        Guid? customerId = null,
        Guid? actorId = null) =>
        new(
            customerId ?? account.Id,
            10m,
            account,
            now,
            actorId ?? account.Id);

    private static AccountResponse Account(
        AccountStatus status = AccountStatus.Active,
        DateTime? blockedUntil = null) =>
        new(
            Guid.NewGuid(),
            "Test Customer",
            "customer@example.com",
            "01000000000",
            "Customer",
            Guid.NewGuid(),
            VerificationLevel.Basic,
            status,
            blockedUntil);

    private static Customer NewCustomer() => new()
    {
        Name = "Fraud Test Customer",
        Email = $"{Guid.NewGuid()}@example.com",
        Phone = "010" + Guid.NewGuid().ToString("N")[..8]
    };

    private static Payment Payment(Guid customerId, Guid walletId, decimal amount) =>
        new(
            customerId,
            null,
            null,
            Guid.NewGuid(),
            walletId,
            "ELECTROCO",
            "METER-100",
            amount,
            0m);

    private static PayLinkDbContext CreateDb()
    {
        var connectionString = Environment.GetEnvironmentVariable(
            "PAYLINK_TEST_CONNECTION");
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

    private sealed class StubRule(FraudDecision decision) : IFraudRule
    {
        public Task<FraudDecision> CheckAsync(
            FraudContext context,
            CancellationToken cancellationToken) =>
            Task.FromResult(decision);
    }
}
