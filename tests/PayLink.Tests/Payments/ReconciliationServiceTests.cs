using Microsoft.EntityFrameworkCore;
using Npgsql;
using PayLink.Api.Features.AccountsWallet.Models;
using PayLink.Api.Features.Payments.DTOs;
using PayLink.Api.Features.Payments.Enums;
using PayLink.Api.Features.Payments.Models;
using PayLink.Api.Features.Payments.Services;
using PayLink.Api.Infrastructure.Persistence;

namespace PayLink.Tests.Payments;

public class ReconciliationServiceTests
{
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

    [Fact]
    public async Task SettlementStatusMismatch_IsIncludedInReport()
    {
        var options = new DbContextOptionsBuilder<PayLinkDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new PayLinkDbContext(options);
        var payment = new Payment(Guid.NewGuid(), null, null, Guid.NewGuid(), Guid.NewGuid(),
            "AQUACO", "ACCOUNT-77", 250m, 2.50m);
        await using var db = CreateDb();

        var customer = new Customer
        {
            Name = "Reconciliation Test",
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

        var payment = new Payment(
            customer.Id,
            null,
            Guid.NewGuid(),
            wallet.Id,
            "AQUACO",
            "ACCOUNT-77",
            250m,
            2.50m);

        payment.TransitionTo(PaymentStatus.FundsHeld);
        payment.TransitionTo(PaymentStatus.SentToBiller);
        payment.TransitionTo(PaymentStatus.Failed, "Biller refused");

        db.Payments.Add(payment);
        await db.SaveChangesAsync();

        var service = new ReconciliationService(db);

        var report = await service.ReconcileAsync(
            new[]
            {
                new SettlementRecordDto(
                    payment.Reference,
                    "AQUA-REF-77",
                    250m,
                    "COMPLETED",
                    DateOnly.FromDateTime(payment.CreatedAt))
            },
            Guid.NewGuid(),
            CancellationToken.None);

        var differences = await service.GetDifferencesAsync(
            report.Id, CancellationToken.None);

        Assert.Equal(report.TotalDifferences, differences.Count);

        Assert.Contains(
            differences,
            d => d.PaymentReference == payment.Reference &&
                d.Type == "STATUS_MISMATCH" &&
                d.PayLinkStatus == "FAILED" &&
                d.BillerStatus == "COMPLETED");
    }
}
