using PayLink.Api.Infrastructure.Messaging.Events;
using PayLink.Api.Features.FeesCommissions.Models;

namespace PayLink.Api.Features.FeesCommissions.Interfaces;

public interface ICommissionService
{
    decimal CalculateCommission(decimal serviceFee);

    Task<CommissionCreditResult> CreditIfEligibleAsync(
        PaymentCompletedEvent payment,
        CancellationToken cancellationToken = default);
}
