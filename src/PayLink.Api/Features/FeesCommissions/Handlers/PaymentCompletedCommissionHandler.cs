using PayLink.Api.Features.FeesCommissions.Interfaces;
using PayLink.Api.Infrastructure.Messaging;
using PayLink.Api.Infrastructure.Messaging.Events;

namespace PayLink.Api.Features.FeesCommissions.Handlers;

public sealed class PaymentCompletedCommissionHandler
    : IEventHandler<PaymentCompletedEvent>
{
    private readonly ICommissionService _commissionService;

    public PaymentCompletedCommissionHandler(
        ICommissionService commissionService)
    {
        ArgumentNullException.ThrowIfNull(commissionService);
        _commissionService = commissionService;
    }

    public async Task HandleAsync(
        PaymentCompletedEvent eventMessage,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(eventMessage);

        await _commissionService.CreditIfEligibleAsync(
            eventMessage,
            cancellationToken);
    }
}
