using Microsoft.EntityFrameworkCore;
using PayLink.Api.Features.AccountsWallet.DTOs;
using PayLink.Api.Features.AccountsWallet.Enums;
using PayLink.Api.Features.AccountsWallet.Interfaces;
using PayLink.Api.Features.AccountsWallet.Models;
using PayLink.Api.Features.Payments.DTOs;
using PayLink.Api.Features.Payments.Enums;
using PayLink.Api.Features.Payments.Models;
using PayLink.Api.Features.Payments.Services;
using PayLink.Api.Infrastructure.Persistence;

namespace PayLink.Tests.Payments;

public sealed class PaymentRefundRequestServiceTests
{
    [Fact]
    public async Task CompletedPayment_CanBeRequestedAndApprovedWithoutChangingPaymentState()
    {
        var options = new DbContextOptionsBuilder<PayLinkDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new PayLinkDbContext(options);
        var customer = new Customer { Name = "Customer", Email = $"{Guid.NewGuid()}@test.local", Phone = "01012345678" };
        var wallet = new Wallet { AccountId = customer.Id };
        db.Customers.Add(customer);
        db.Wallets.Add(wallet);
        var payment = new Payment(customer.Id, null, null, Guid.NewGuid(), wallet.Id,
            "ELECTROCO", "METER-1", 100m, 2.50m);
        payment.TransitionTo(PaymentStatus.FundsHeld);
        payment.TransitionTo(PaymentStatus.SentToBiller);
        payment.TransitionTo(PaymentStatus.Completed);
        db.Payments.Add(payment);
        await db.SaveChangesAsync();
        var service = new PaymentRefundRequestService(db, new RecordingWallet());

        var created = await service.CreateAsync(payment.Id, customer.Id,
            new CreateRefundRequest(50m, "Customer mistake"), default);
        var approved = await service.DecideAsync(payment.Id, created.Id, customer.Id, true, default);

        Assert.Equal("Approved", approved.Status);
        Assert.Equal(PaymentStatus.Completed, (await db.Payments.SingleAsync()).Status);
    }

    [Fact]
    public async Task RefundRequest_CannotBeCreatedForFailedPayment()
    {
        var options = new DbContextOptionsBuilder<PayLinkDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new PayLinkDbContext(options);
        var customer = new Customer { Name = "Customer", Email = $"{Guid.NewGuid()}@test.local", Phone = "01012345678" };
        var wallet = new Wallet { AccountId = customer.Id };
        db.Customers.Add(customer);
        db.Wallets.Add(wallet);
        var payment = new Payment(customer.Id, null, null, Guid.NewGuid(), wallet.Id,
            "ELECTROCO", "METER-1", 100m, 2.50m);
        payment.TransitionTo(PaymentStatus.Rejected);
        db.Payments.Add(payment);
        await db.SaveChangesAsync();
        var service = new PaymentRefundRequestService(db, new RecordingWallet());

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateAsync(payment.Id,
            customer.Id, new CreateRefundRequest(20m, "Mistake"), default));
    }

    private sealed class RecordingWallet : IWalletService
    {
        public Task CreditRefundAsync(Guid walletId, decimal amount, Guid refundRequestId, Guid paymentId,
            Guid actorId, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<WalletBalanceResponse> GetBalanceAsync(Guid walletId) => throw new NotImplementedException();
        public Task TopUpAsync(Guid walletId, decimal amount, TopUpSource source, Guid referenceId, Guid actorId, string? cardNumber = null) => throw new NotImplementedException();
        public Task<List<LedgerEntry>> GetHistoryAsync(Guid walletId) => throw new NotImplementedException();
        public Task<bool> ReserveAsync(Guid walletId, decimal amount, Guid paymentId, Guid actorId) => throw new NotImplementedException();
        public Task CaptureAsync(Guid paymentId, Guid actorId) => throw new NotImplementedException();
        public Task ReleaseAsync(Guid paymentId, Guid actorId) => throw new NotImplementedException();
        public Task<CommissionCreditOutcome> CreditCommissionAsync(Guid agentWalletId, Guid agentId, decimal amount,
            Guid paymentId, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }
}
