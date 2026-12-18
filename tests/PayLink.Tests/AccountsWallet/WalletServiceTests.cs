using Microsoft.EntityFrameworkCore;
using Npgsql;
using PayLink.Api.Features.AccountsWallet.Enums;
using PayLink.Api.Features.AccountsWallet.Models;
using PayLink.Api.Features.AccountsWallet.Repositories;
using PayLink.Api.Features.AccountsWallet.Services;
using PayLink.Api.Infrastructure.Persistence;
using Xunit;

namespace PayLink.Tests.AccountsWallet;

public class WalletServiceTests
{
    private static PayLinkDbContext CreateDb()
    {
        var connectionString =
            Environment.GetEnvironmentVariable(
                "PAYLINK_TEST_CONNECTION");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Test connection string is missing.");
        }

        var connection =
            new NpgsqlConnectionStringBuilder(connectionString);

        if (connection.Database != "paylink_wallet_test")
        {
            throw new InvalidOperationException(
                "Use the dedicated testing database.");
        }

        var options =
            new DbContextOptionsBuilder<PayLinkDbContext>()
                .UseNpgsql(connectionString)
                .Options;

        return new PayLinkDbContext(options);
    }

    private static async Task<(Guid AccountId, Guid WalletId)>
        CreateWalletAsync(PayLinkDbContext db)
    {
        var customer = new Customer
        {
            Name = "Test Customer",
            Email = $"{Guid.NewGuid()}@example.com",
            Phone = "010" + Guid.NewGuid().ToString("N")[..8]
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

    private static WalletService CreateService(
        PayLinkDbContext db)
    {
        return new WalletService(
            new WalletRepository(db),
            new AccountRepository(db),
            db);
    }

    [Fact]
    public async Task TopUp_ShouldIncreaseAvailableBalance()
    {
        await using var db = CreateDb();

        var ids = await CreateWalletAsync(db);
        var service = CreateService(db);
        var referenceId = Guid.NewGuid();

        await service.TopUpAsync(
            ids.WalletId,
            1000m,
            TopUpSource.Card,
            referenceId,
            ids.AccountId);

        var balance = await service.GetBalanceAsync(
            ids.WalletId);

        Assert.Equal(1000m, balance.AvailableBalance);
        Assert.Equal(0m, balance.HeldBalance);

        Assert.True(await db.TopUps.AnyAsync(
            t => t.Id == referenceId));

        Assert.Single(await db.LedgerEntries
            .Where(e => e.ReferenceId == referenceId)
            .ToListAsync());

        Assert.True(await db.AuditLogs.AnyAsync(
            a => a.EntityId == referenceId &&
                 a.ActorId == ids.AccountId));
    }

    [Fact]
    public async Task DuplicateTopUp_ShouldCreditOnlyOnce()
    {
        await using var db = CreateDb();

        var ids = await CreateWalletAsync(db);
        var service = CreateService(db);
        var referenceId = Guid.NewGuid();

        await service.TopUpAsync(
            ids.WalletId, 500m,
            TopUpSource.Card,
            referenceId, ids.AccountId);

        await service.TopUpAsync(
            ids.WalletId, 500m,
            TopUpSource.Card,
            referenceId, ids.AccountId);

        var balance = await service.GetBalanceAsync(
            ids.WalletId);

        Assert.Equal(500m, balance.AvailableBalance);

        Assert.Single(await db.LedgerEntries
            .Where(e => e.ReferenceId == referenceId)
            .ToListAsync());
    }

    [Fact]
    public async Task InvalidTopUp_ShouldBeRejected()
    {
        await using var db = CreateDb();

        var ids = await CreateWalletAsync(db);
        var service = CreateService(db);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => service.TopUpAsync(
                ids.WalletId,
                -100m,
                TopUpSource.Card,
                Guid.NewGuid(),
                ids.AccountId));

        var balance = await service.GetBalanceAsync(
            ids.WalletId);

        Assert.Equal(0m, balance.AvailableBalance);
    }
    [Fact]
    public async Task ReserveAndCapture_ShouldDeductMoneyOnce()
    {
        await using var db = CreateDb();

        var ids = await CreateWalletAsync(db);
        var service = CreateService(db);

        await service.TopUpAsync(
            ids.WalletId,
            1000m,
            TopUpSource.Card,
            Guid.NewGuid(),
            ids.AccountId);

        var paymentId = Guid.NewGuid();

        var reserved = await service.ReserveAsync(
            ids.WalletId,
            352.50m,
            paymentId,
            ids.AccountId);

        Assert.True(reserved);

        // Repeat the same reservation

        Assert.True(await service.ReserveAsync(
            ids.WalletId,
            352.50m,
            paymentId,
            ids.AccountId));

        var balance = await service.GetBalanceAsync(
            ids.WalletId);

        Assert.Equal(647.50m, balance.AvailableBalance);
        Assert.Equal(352.50m, balance.HeldBalance);

        // Capture twice

        await service.CaptureAsync(
            paymentId, ids.AccountId);

        await service.CaptureAsync(
            paymentId, ids.AccountId);

        balance = await service.GetBalanceAsync(
            ids.WalletId);

        Assert.Equal(647.50m, balance.AvailableBalance);
        Assert.Equal(0m, balance.HeldBalance);

        var hold = await db.Holds.SingleAsync(
            h => h.PaymentId == paymentId);

        Assert.Equal(HoldStatus.Captured, hold.Status);

        Assert.Single(await db.LedgerEntries
            .Where(e => e.PaymentId == paymentId &&
                        e.Type == LedgerEntryType.Capture)
            .ToListAsync());

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.ReleaseAsync(
                paymentId, ids.AccountId));
    }
    [Fact]
    public async Task ReserveAndRelease_ShouldRestoreBalance()
    {
        await using var db = CreateDb();

        var ids = await CreateWalletAsync(db);
        var service = CreateService(db);

        await service.TopUpAsync(
            ids.WalletId,
            1000m,
            TopUpSource.Card,
            Guid.NewGuid(),
            ids.AccountId);

        var paymentId = Guid.NewGuid();

        Assert.True(await service.ReserveAsync(
            ids.WalletId,
            352.50m,
            paymentId,
            ids.AccountId));

        await service.ReleaseAsync(
            paymentId, ids.AccountId);

        // Duplicate release

        await service.ReleaseAsync(
            paymentId, ids.AccountId);

        var balance = await service.GetBalanceAsync(
            ids.WalletId);

        Assert.Equal(1000m, balance.AvailableBalance);
        Assert.Equal(0m, balance.HeldBalance);

        var hold = await db.Holds.SingleAsync(
            h => h.PaymentId == paymentId);

        Assert.Equal(HoldStatus.Released, hold.Status);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CaptureAsync(
                paymentId, ids.AccountId));
    }
    [Fact]
    public async Task Reserve_ShouldRejectInsufficientBalance()
    {
        await using var db = CreateDb();

        var ids = await CreateWalletAsync(db);
        var service = CreateService(db);

        await service.TopUpAsync(
            ids.WalletId,
            100m,
            TopUpSource.Card,
            Guid.NewGuid(),
            ids.AccountId);

        var paymentId = Guid.NewGuid();

        var result = await service.ReserveAsync(
            ids.WalletId,
            200m,
            paymentId,
            ids.AccountId);

        Assert.False(result);

        var balance = await service.GetBalanceAsync(
            ids.WalletId);

        Assert.Equal(100m, balance.AvailableBalance);
        Assert.Equal(0m, balance.HeldBalance);

        Assert.False(await db.Holds.AnyAsync(
            h => h.PaymentId == paymentId));
    }
    [Fact]
    public async Task ConcurrentPayments_ShouldNotOverspend()
    {
        await using var setupDb = CreateDb();

        var ids = await CreateWalletAsync(setupDb);
        var setupService = CreateService(setupDb);

        await setupService.TopUpAsync(
            ids.WalletId,
            100m,
            TopUpSource.Card,
            Guid.NewGuid(),
            ids.AccountId);

        // Separate contexts for concurrent operations

        await using var db1 = CreateDb();
        await using var db2 = CreateDb();

        var service1 = CreateService(db1);
        var service2 = CreateService(db2);

        var payment1 = Guid.NewGuid();
        var payment2 = Guid.NewGuid();

        // Execute both reservations concurrently

        var results = await Task.WhenAll(
            service1.ReserveAsync(
                ids.WalletId,
                80m,
                payment1,
                ids.AccountId),

            service2.ReserveAsync(
                ids.WalletId,
                80m,
                payment2,
                ids.AccountId)
        );

        // Exactly one succeeds

        Assert.Single(results, r => r);

        Assert.Single(results, r => !r);

        // Verify final database state

        await using var verifyDb = CreateDb();

        var verifyService = CreateService(verifyDb);

        var balance = await verifyService
            .GetBalanceAsync(ids.WalletId);

        Assert.Equal(20m, balance.AvailableBalance);
        Assert.Equal(80m, balance.HeldBalance);

        var holds = await verifyDb.Holds
            .Where(h => h.WalletId == ids.WalletId &&
                        h.Status == HoldStatus.Active)
            .ToListAsync();

        Assert.Single(holds);

        Assert.True(balance.AvailableBalance >= 0m);
    }
    private static async Task<Guid> CreateAgentWalletAsync(
        PayLinkDbContext db)
    {
        var agent = new Agent
        {
            Name = "Test Agent",
            Email = $"{Guid.NewGuid()}@example.com",
            Phone = "010" + Guid.NewGuid().ToString("N")[..8],
            AgentCode = Guid.NewGuid().ToString(),
            TerminalId = Guid.NewGuid().ToString()
        };

        var wallet = new Wallet
        {
            AccountId = agent.Id
        };

        db.Agents.Add(agent);
        db.Wallets.Add(wallet);

        await db.SaveChangesAsync();

        return wallet.Id;
    }
    private static async Task<Guid> CreateCapturedPaymentAsync(
        WalletService service,
        Guid walletId,
        Guid accountId)
    {
        await service.TopUpAsync(
            walletId,
            1000m,
            TopUpSource.Card,
            Guid.NewGuid(),
            accountId);

        var paymentId = Guid.NewGuid();

        Assert.True(await service.ReserveAsync(
            walletId,
            352.50m,
            paymentId,
            accountId));

        await service.CaptureAsync(
            paymentId,
            accountId);

        return paymentId;
    }
    [Fact]
    public async Task Commission_ShouldCreditAgentOnlyOnce()
    {
        await using var db = CreateDb();

        var ids = await CreateWalletAsync(db);
        var agentWalletId = await CreateAgentWalletAsync(db);
        var agentId = await GetWalletOwnerAsync(db, agentWalletId);

        var service = CreateService(db);

        var paymentId = await CreateCapturedPaymentAsync(
            service,
            ids.WalletId,
            ids.AccountId);

        // First commission

        await service.CreditCommissionAsync(
            agentWalletId,
            agentId,
            1.00m,
            paymentId,
            ids.AccountId);

        // Duplicate commission

        await service.CreditCommissionAsync(
            agentWalletId,
            agentId,
            1.00m,
            paymentId,
            ids.AccountId);

        var balance = await service.GetBalanceAsync(
            agentWalletId);

        Assert.Equal(1.00m, balance.AvailableBalance);
        Assert.Equal(0m, balance.HeldBalance);

        Assert.Single(await db.LedgerEntries
            .Where(e =>
                e.PaymentId == paymentId &&
                e.Type == LedgerEntryType.Commission)
            .ToListAsync());

        Assert.Single(await db.AuditLogs
            .Where(a =>
                a.EntityId == paymentId &&
                a.Action == "CreditCommission")
            .ToListAsync());
    }
    [Fact]
    public async Task Commission_ShouldRejectUncapturedPayment()
    {
        await using var db = CreateDb();

        var ids = await CreateWalletAsync(db);
        var agentWalletId = await CreateAgentWalletAsync(db);
        var agentId = await GetWalletOwnerAsync(db, agentWalletId);

        var service = CreateService(db);

        await service.TopUpAsync(
            ids.WalletId,
            1000m,
            TopUpSource.Card,
            Guid.NewGuid(),
            ids.AccountId);

        var paymentId = Guid.NewGuid();

        Assert.True(await service.ReserveAsync(
            ids.WalletId,
            352.50m,
            paymentId,
            ids.AccountId));

        // Payment is held but not captured

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CreditCommissionAsync(
                agentWalletId,
                agentId,
                1.00m,
                paymentId,
                ids.AccountId));

        var balance = await service.GetBalanceAsync(
            agentWalletId);

        Assert.Equal(0m, balance.AvailableBalance);
    }
    [Fact]
    public async Task Commission_ShouldRejectDifferentAgent()
    {
        await using var db = CreateDb();

        var ids = await CreateWalletAsync(db);

        var agentWallet1 = await CreateAgentWalletAsync(db);
        var agentWallet2 = await CreateAgentWalletAsync(db);
        var agentId1 = await GetWalletOwnerAsync(db, agentWallet1);
        var agentId2 = await GetWalletOwnerAsync(db, agentWallet2);

        var service = CreateService(db);

        var paymentId = await CreateCapturedPaymentAsync(
            service,
            ids.WalletId,
            ids.AccountId);

        await service.CreditCommissionAsync(
            agentWallet1,
            agentId1,
            1.00m,
            paymentId,
            ids.AccountId);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CreditCommissionAsync(
                agentWallet2,
                agentId2,
                1.00m,
                paymentId,
                ids.AccountId));

        var balance1 = await service.GetBalanceAsync(
            agentWallet1);

        var balance2 = await service.GetBalanceAsync(
            agentWallet2);

        Assert.Equal(1.00m, balance1.AvailableBalance);
        Assert.Equal(0m, balance2.AvailableBalance);
    }

    private static Task<Guid> GetWalletOwnerAsync(
        PayLinkDbContext db,
        Guid walletId)
    {
        return db.Wallets
            .Where(wallet => wallet.Id == walletId)
            .Select(wallet => wallet.AccountId)
            .SingleAsync();
    }

}
