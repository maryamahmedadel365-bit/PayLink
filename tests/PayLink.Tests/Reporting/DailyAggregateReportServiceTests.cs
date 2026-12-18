using Microsoft.EntityFrameworkCore;
using PayLink.Api.Features.FeesCommissions.Models;
using PayLink.Api.Features.Payments.Enums;
using PayLink.Api.Features.Payments.Models;
using PayLink.Api.Features.Reporting.Services;
using PayLink.Api.Infrastructure.Persistence;

namespace PayLink.Tests.Reporting;

public sealed class DailyAggregateReportServiceTests
{
    [Fact]
    public async Task GetAsync_groups_payments_fees_commissions_and_failures_by_biller()
    {
        await using var db = CreateDb();
        var customerId = Guid.NewGuid();
        var walletId = Guid.NewGuid();
        var serviceId = Guid.NewGuid();

        var completed = CreatePayment(customerId, walletId, serviceId, "AQUACO", 100m, 2.50m);
        completed.TransitionTo(PaymentStatus.FundsHeld);
        completed.TransitionTo(PaymentStatus.SentToBiller);
        completed.TransitionTo(PaymentStatus.Completed);

        var failed = CreatePayment(customerId, walletId, serviceId, "AQUACO", 50m, 1.25m);
        failed.TransitionTo(PaymentStatus.FundsHeld);
        failed.TransitionTo(PaymentStatus.SentToBiller);
        failed.TransitionTo(PaymentStatus.Failed, "Biller refused");

        var otherBiller = CreatePayment(customerId, walletId, serviceId, "ELECTROCO", 75m, 1.75m);
        otherBiller.TransitionTo(PaymentStatus.FundsHeld);
        otherBiller.TransitionTo(PaymentStatus.SentToBiller);
        otherBiller.TransitionTo(PaymentStatus.Completed);

        db.Payments.AddRange(completed, failed, otherBiller);
        var commission = new CommissionRecord
        {
            PaymentId = completed.Id,
            AgentWalletId = Guid.NewGuid(),
            ActorId = Guid.NewGuid(),
            EventId = Guid.NewGuid(),
            PaymentReference = completed.Reference,
            ServiceFee = completed.Fee,
            CommissionAmount = 1.00m
        };
        commission.MarkCredited(DateTime.UtcNow);
        db.CommissionRecords.Add(commission);
        await db.SaveChangesAsync();

        var now = DateTime.UtcNow;
        var report = await new DailyAggregateReportService(db).GetAsync(
            now.AddMinutes(-1),
            now.AddMinutes(1));

        var aqua = Assert.Single(report.Billers, biller => biller.BillerCode == "AQUACO");
        Assert.Equal(2, aqua.PaymentCount);
        Assert.Equal(2.50m, aqua.FeesEarned);
        Assert.Equal(1.00m, aqua.CommissionsPaid);
        Assert.Equal(1, aqua.FailureCount);
        Assert.Equal(3, report.PaymentCount);
        Assert.Equal(4.25m, report.FeesEarned);
        Assert.Equal(1.00m, report.CommissionsPaid);
        Assert.Equal(1, report.FailureCount);
    }

    [Fact]
    public async Task GetAsync_rejects_non_utc_or_invalid_ranges()
    {
        await using var db = CreateDb();
        var service = new DailyAggregateReportService(db);
        var utc = DateTime.UtcNow;

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.GetAsync(utc, utc.AddDays(32)));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.GetAsync(utc.AddHours(1), utc));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.GetAsync(DateTime.SpecifyKind(utc, DateTimeKind.Local), utc.AddHours(1)));
    }

    private static Payment CreatePayment(
        Guid customerId,
        Guid walletId,
        Guid serviceId,
        string billerCode,
        decimal amount,
        decimal fee) => new(
            customerId,
            null,
            null,
            serviceId,
            walletId,
            billerCode,
            "ACCOUNT-REPORT",
            amount,
            fee);

    private static PayLinkDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<PayLinkDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new PayLinkDbContext(options);
    }
}
