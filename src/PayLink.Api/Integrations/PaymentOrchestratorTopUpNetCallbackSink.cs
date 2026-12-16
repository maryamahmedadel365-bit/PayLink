using PayLink.Api.Features.FeesCommissions.Models;
using PayLink.Api.Features.Payments.Services;
using PayLink.Api.Integrations.Billers.TopUpNet;

namespace PayLink.Api.Integrations;

/// <summary>Routes authenticated-by-network mock/provider callbacks into the payment state machine.
/// Callback receipt de-duplication is handled by TopUpNetCallbackController.
/// </summary>
public sealed class PaymentOrchestratorTopUpNetCallbackSink(
    PaymentOrchestrator payments, CommissionActorOptions actorOptions) : ITopUpNetCallbackSink
{
    public Task<bool> HandleAsync(TopUpNetCallback callback, CancellationToken cancellationToken) =>
        payments.HandleTopUpNetCallbackAsync(
            callback.TransactionReference,
            callback.Status.Equals("success", StringComparison.OrdinalIgnoreCase),
            callback.ProviderReference,
            callback.ErrorCode,
            actorOptions.SystemActorId,
            cancellationToken);
}
