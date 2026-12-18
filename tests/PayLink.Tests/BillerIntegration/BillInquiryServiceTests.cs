using Microsoft.EntityFrameworkCore;
using PayLink.Api.Features.AccountsWallet.Models;
using PayLink.Api.Features.BillerCatalog.Models;
using PayLink.Api.Features.Payments.Contracts;
using PayLink.Api.Features.Payments.DTOs;
using PayLink.Api.Features.Payments.Enums;
using PayLink.Api.Features.Payments.Services;
using PayLink.Api.Infrastructure.Persistence;

namespace PayLink.Tests.BillerIntegration;

public sealed class BillInquiryServiceTests
{
    [Fact]
    public async Task Inquiry_PersistsProviderAmountAndCalculatedFee()
    {
        var options = new DbContextOptionsBuilder<PayLinkDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new PayLinkDbContext(options);
        var customer = new Customer
        {
            Name = "Customer",
            Email = $"{Guid.NewGuid()}@test.local",
            Phone = "01012345678"
        };
        var biller = new Biller
        {
            Code = "ELECTROCO",
            Name = "ElectroCo",
            IsEnabled = true,
            Services =
            [
                new BillerService
                {
                    Id = Guid.NewGuid(),
                    Code = "ELECTRICITY",
                    IsEnabled = true
                }
            ]
        };
        db.Customers.Add(customer);
        db.Billers.Add(biller);
        await db.SaveChangesAsync();

        var service = new BillInquiryService(db, new FakeFactory(new FakeAdapter()), new FakeFees());
        var result = await service.InquireAsync(new BillInquiryRequest(customer.Id,
            biller.Services[0].Id, "ELECTROCO", "METER-100"), customer.Id, default);

        Assert.Equal(350m, result.Amount);
        Assert.Equal(2.50m, result.Fee);
        Assert.Equal(352.50m, result.Total);
        Assert.NotEqual(Guid.Empty, result.InquiryId);
        Assert.True(await db.BillInquiries.AnyAsync(x => x.Id == result.InquiryId));
    }

    [Fact]
    public async Task Inquiry_RejectsProviderRefusalWithoutPersisting()
    {
        var options = new DbContextOptionsBuilder<PayLinkDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new PayLinkDbContext(options);
        var customer = new Customer
        {
            Name = "Customer",
            Email = $"{Guid.NewGuid()}@test.local",
            Phone = "01012345678"
        };
        var biller = new Biller
        {
            Code = "ELECTROCO",
            Name = "ElectroCo",
            IsEnabled = true,
            Services =
            [
                new BillerService
                {
                    Id = Guid.NewGuid(),
                    Code = "ELECTRICITY",
                    IsEnabled = true
                }
            ]
        };
        db.Customers.Add(customer);
        db.Billers.Add(biller);
        await db.SaveChangesAsync();

        var service = new BillInquiryService(db,
            new FakeFactory(new FakeAdapter(BillerResultStatus.Refused)), new FakeFees());

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.InquireAsync(
            new BillInquiryRequest(customer.Id, biller.Services[0].Id, "ELECTROCO", "REFUSE-1"),
            customer.Id, default));
        Assert.Empty(db.BillInquiries);
    }

    private sealed class FakeAdapter(BillerResultStatus status = BillerResultStatus.Confirmed) : IBillerAdapter
    {
        public Task<BillerInquiryResult> InquireAsync(BillerInquiryCommand command, CancellationToken ct) =>
            Task.FromResult(new BillerInquiryResult(status, status == BillerResultStatus.Confirmed ? 350m : null));
        public Task<BillerPaymentResult> PayAsync(BillerPaymentCommand command, CancellationToken ct) =>
            Task.FromResult(new BillerPaymentResult(BillerResultStatus.Confirmed));
        public Task<BillerPaymentResult> QueryStatusAsync(string reference, CancellationToken ct) =>
            Task.FromResult(new BillerPaymentResult(BillerResultStatus.Confirmed));
    }

    private sealed class FakeFactory(IBillerAdapter adapter) : IBillerAdapterFactory
    {
        public IBillerAdapter GetAdapter(string billerCode) => adapter;
    }

    private sealed class FakeFees : IFeeCalculator
    {
        public Task<decimal> CalculateAsync(Guid serviceId, string billerCode, decimal amount,
            DateTime at, CancellationToken cancellationToken) => Task.FromResult(2.50m);
    }
}
