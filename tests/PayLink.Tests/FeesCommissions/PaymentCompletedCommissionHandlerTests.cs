using Microsoft.Extensions.DependencyInjection;
using PayLink.Api.Features.FeesCommissions.Handlers;
using PayLink.Api.Features.FeesCommissions.Interfaces;
using PayLink.Api.Features.FeesCommissions.Models;
using PayLink.Api.Infrastructure.Messaging;
using PayLink.Api.Infrastructure.Messaging.Events;

namespace PayLink.Tests.FeesCommissions;

public sealed class PaymentCompletedCommissionHandlerTests
{
    [Fact]
    public async Task HandleAsync_forwards_the_completed_payment_without_a_caller_actor()
    {
        var commission = new RecordingCommissionService();
        var handler = new PaymentCompletedCommissionHandler(commission);
        var payment = new PaymentCompletedEvent(
            EventId: Guid.NewGuid(),
            PaymentId: Guid.NewGuid(),
            PaymentReference: "PAY-1001",
            CustomerId: Guid.NewGuid(),
            AgentId: Guid.NewGuid(),
            AgentWalletId: Guid.NewGuid(),
            ServiceFee: 2.50m,
            Currency: "EGP",
            OccurredAt: DateTimeOffset.UtcNow,
            Version: 1);

        await handler.HandleAsync(payment);

        Assert.Same(payment, commission.Payment);
        Assert.Equal(1, commission.CallCount);
    }

    [Fact]
    public async Task InProcessEventBus_dispatches_to_registered_handlers()
    {
        var handledEvents = new List<string>();
        var services = new ServiceCollection()
            .AddSingleton(handledEvents)
            .AddScoped<IEventHandler<string>, RecordingEventHandler>()
            .BuildServiceProvider();
        var bus = new InProcessEventBus(
            services.GetRequiredService<IServiceScopeFactory>());

        await bus.PublishAsync("payment-completed");

        Assert.Equal(["payment-completed"], handledEvents);
    }

    private sealed class RecordingCommissionService : ICommissionService
    {
        public PaymentCompletedEvent? Payment { get; private set; }

        public int CallCount { get; private set; }

        public decimal CalculateCommission(decimal serviceFee)
        {
            throw new NotImplementedException();
        }

        public Task<CommissionCreditResult> CreditIfEligibleAsync(
            PaymentCompletedEvent payment,
            CancellationToken cancellationToken = default)
        {
            Payment = payment;
            CallCount++;
            return Task.FromResult(
                new CommissionCreditResult(
                    CommissionCreditStatus.Credited,
                    1.00m,
                    "credited"));
        }
    }

    private sealed class RecordingEventHandler : IEventHandler<string>
    {
        private readonly List<string> _handledEvents;

        public RecordingEventHandler(List<string> handledEvents)
        {
            _handledEvents = handledEvents;
        }

        public Task HandleAsync(
            string eventMessage,
            CancellationToken cancellationToken = default)
        {
            _handledEvents.Add(eventMessage);
            return Task.CompletedTask;
        }
    }
}
