using Microsoft.EntityFrameworkCore;
using PayLink.Api.Features.Payments.DTOs;
using PayLink.Api.Features.Payments.Enums;
using PayLink.Api.Features.Payments.Models;
using PayLink.Api.Features.Payments.Services;
using PayLink.Api.Infrastructure.Persistence;

namespace PayLink.Tests.Payments;

public class ReconciliationServiceTests
{
    [Fact]
    public async Task SettlementStatusMismatch_IsIncludedInReport()
    {
        var options = new DbContextOptionsBuilder<PayLinkDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new PayLinkDbContext(options);
        var payment = new Payment(Guid.NewGuid(), null, null, Guid.NewGuid(), Guid.NewGuid(),
            "AQUACO", "ACCOUNT-77", 250m, 2.50m);
        payment.TransitionTo(PaymentStatus.FundsHeld);
        payment.TransitionTo(PaymentStatus.SentToBiller);
        payment.TransitionTo(PaymentStatus.Failed, "Biller refused");
        db.Payments.Add(payment);
        await db.SaveChangesAsync();

        var service = new ReconciliationService(db);
        var report = await service.ReconcileAsync(new[]
        {
            new SettlementRecordDto(payment.Reference, "AQUA-REF-77", 250m, "COMPLETED", DateOnly.FromDateTime(payment.CreatedAt))
        }, Guid.NewGuid(), CancellationToken.None);
        var differences = await service.GetDifferencesAsync(report.Id, CancellationToken.None);

        Assert.Equal(1, report.TotalDifferences);
        Assert.Contains(differences, d => d.Type == "STATUS_MISMATCH" &&
            d.PayLinkStatus == "FAILED" && d.BillerStatus == "COMPLETED");
    }
}
