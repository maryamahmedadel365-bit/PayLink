using Microsoft.EntityFrameworkCore;
using PayLink.Api.Features.BillerCatalog.Models;
using PayLink.Api.Infrastructure.Persistence;

namespace PayLink.Api.Features.BillerCatalog.Services;

/// <summary>Seeds the required mock billers for a fresh local development database.</summary>
public static class BillerCatalogBootstrap
{
    private sealed record SeedBiller(Guid Id, string Code, string Name, string Category, string Protocol,
        Guid ServiceId, string ServiceCode, string ServiceName, string FieldName, string FieldLabel, string Pattern);

    private static readonly SeedBiller[] RequiredBillers =
    [
        new(Guid.Parse("10000000-0000-4000-8000-000000000001"), "ELECTROCO", "ElectroCo", "Electricity", "REST JSON",
            Guid.Parse("20000000-0000-4000-8000-000000000001"), "ELECTRICITY", "Electricity bill", "meterNumber", "Meter number", "^[A-Za-z0-9-]{3,30}$"),
        new(Guid.Parse("10000000-0000-4000-8000-000000000002"), "AQUACO", "AquaCo", "Water", "XML",
            Guid.Parse("20000000-0000-4000-8000-000000000002"), "WATER", "Water bill", "customerNumber", "Customer number", "^[A-Za-z0-9-]{3,30}$"),
        new(Guid.Parse("10000000-0000-4000-8000-000000000003"), "TOPUPNET", "TopUpNet", "Mobile", "Async JSON",
            Guid.Parse("20000000-0000-4000-8000-000000000003"), "MOBILE_TOPUP", "Mobile top-up", "phoneNumber", "Phone number", "^\\+?[0-9]{10,15}$")
    ];

    public static async Task RunAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PayLinkDbContext>();
        foreach (var seed in RequiredBillers)
        {
            var biller = await db.Billers.Include(x => x.Services)
                .SingleOrDefaultAsync(x => x.Code == seed.Code);
            if (biller is null)
            {
                biller = new Biller
                {
                    Id = seed.Id,
                    Code = seed.Code,
                    Name = seed.Name,
                    Category = seed.Category,
                    Protocol = seed.Protocol,
                    IsEnabled = true
                };
                db.Billers.Add(biller);
            }

            if (biller.Services.Any(x => x.Code == seed.ServiceCode)) continue;
            var service = new BillerService
            {
                Id = seed.ServiceId,
                BillerId = biller.Id,
                Code = seed.ServiceCode,
                Name = seed.ServiceName,
                MinimumAmount = 5m,
                MaximumAmount = 10000m,
                IsEnabled = true
            };
            service.InputFields.Add(new BillerInputField
            {
                Id = Guid.NewGuid(),
                BillerServiceId = service.Id,
                Name = seed.FieldName,
                Label = seed.FieldLabel,
                DataType = "string",
                IsRequired = true,
                ValidationPattern = seed.Pattern
            });
            biller.Services.Add(service);
        }
        await db.SaveChangesAsync();
    }
}
