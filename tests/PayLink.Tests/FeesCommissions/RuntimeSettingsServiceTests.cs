using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PayLink.Api.Features.AccountsWallet.Models;
using PayLink.Api.Features.FeesCommissions.DTOs;
using PayLink.Api.Features.FeesCommissions.Models;
using PayLink.Api.Features.FeesCommissions.Services;
using PayLink.Api.Features.Payments.Fraud;
using PayLink.Api.Infrastructure.Persistence;

namespace PayLink.Tests.FeesCommissions;

public sealed class RuntimeSettingsServiceTests
{
    [Fact]
    public async Task Update_ChangesLiveValuesAndWritesAudit()
    {
        var options = new DbContextOptionsBuilder<PayLinkDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new PayLinkDbContext(options);
        var actor = new Customer { Name = "Admin", Email = $"{Guid.NewGuid()}@test.local", Phone = "01012345678" };
        db.Customers.Add(actor);
        await db.SaveChangesAsync();
        var fees = new FeeRulesOptions();
        var fraud = Options.Create(new PaymentFraudOptions());
        var service = new RuntimeSettingsService(db, fees, fraud);

        var result = await service.UpdateAsync(new RuntimeSettingsUpdateRequest(
            ElectricityWaterFixedFee: 3.25m, BasicDailyLimitEgp: 6000m), actor.Id, default);

        Assert.Equal(3.25m, result.ElectricityWaterFixedFee);
        Assert.Equal(6000m, fraud.Value.BasicDailyLimitEgp);
        var audit = Assert.Single(db.AuditLogs);
        Assert.Contains("Old:", audit.Details);
        Assert.Contains("New:", audit.Details);
    }

    [Fact]
    public async Task Update_RejectsInvalidValuesWithoutChangingSettings()
    {
        var options = new DbContextOptionsBuilder<PayLinkDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new PayLinkDbContext(options);
        var fees = new FeeRulesOptions();
        var service = new RuntimeSettingsService(db, fees, Options.Create(new PaymentFraudOptions()));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateAsync(
            new RuntimeSettingsUpdateRequest(ElectricityWaterFixedFee: -1m), Guid.NewGuid(), default));
        Assert.Equal(2.50m, fees.ElectricityWaterFixedFee);
        Assert.Empty(db.AuditLogs);
    }
}
