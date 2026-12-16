namespace PayLink.Api.Integrations.Billers.TopUpNet;

public sealed record TopUpNetCallback(string EventId, string TransactionReference,
    string Status, string? ProviderReference = null, string? ErrorCode = null);

public interface ITopUpNetCallbackSink
{
    Task<bool> HandleAsync(TopUpNetCallback callback, CancellationToken cancellationToken);
}
