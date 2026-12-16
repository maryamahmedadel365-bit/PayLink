using Microsoft.EntityFrameworkCore;
using PayLink.Api.Features.BillerCatalog.Models;
using PayLink.Api.Features.BillerCatalog.Services;
using PayLink.Api.Infrastructure.Persistence;

namespace PayLink.Tests.BillerIntegration;

public sealed class BillerCatalogServiceTests
{
    [Fact]
    public async Task ValidatePaymentAsync_RejectsDisabledServiceAndInvalidInputs()
    {
        var options = new DbContextOptionsBuilder<PayLinkDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new PayLinkDbContext(options);
        var biller = new Biller
        {
            Id = Guid.NewGuid(),
            Code = "ELECTROCO",
            Name = "ElectroCo",
            Category = "ELECTRICITY",
            Protocol = "REST_JSON",
            IsEnabled = true,
            Services =
            [
                new BillerService
                {
                    Id = Guid.NewGuid(), Code = "ELECTRICITY", Name = "Electricity",
                    MinimumAmount = 5m, MaximumAmount = 10000m, IsEnabled = false,
                    InputFields =
                    [
                        new BillerInputField { Id = Guid.NewGuid(), Name = "meterNumber",
                            Label = "Meter number", IsRequired = true, ValidationPattern = "^[0-9]{6}$" }
                    ]
                }
            ]
        };
        db.Billers.Add(biller);
        await db.SaveChangesAsync();
        var service = new BillerCatalogService(db);
        var serviceId = biller.Services.Single().Id;

        var result = await service.ValidatePaymentAsync(serviceId, 4m,
            new Dictionary<string, string> { ["meterNumber"] = "ABC" }, default);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, x => x.Contains("disabled"));
        Assert.Contains(result.Errors, x => x.Contains("between"));
        Assert.Contains(result.Errors, x => x.Contains("invalid format"));
    }
}
