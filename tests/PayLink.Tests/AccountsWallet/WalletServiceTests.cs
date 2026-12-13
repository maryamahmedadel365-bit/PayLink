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
}