using PayLink.Api.Features.FeesCommissions.Models;

namespace PayLink.Api.Features.FeesCommissions.Interfaces;

public interface ICommissionRepository
{
    Task<CommissionRecord?> GetByPaymentIdAsync(
        Guid paymentId,
        bool tracked = false,
        CancellationToken cancellationToken = default);

    void Add(CommissionRecord record);

    Task<bool> TryAddPendingAsync(
        CommissionRecord record,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(
        CancellationToken cancellationToken = default);
}
