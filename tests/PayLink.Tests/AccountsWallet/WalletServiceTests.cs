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

    Assert.Single(results.Where(r => r));

    Assert.Single(results.Where(r => !r));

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
}