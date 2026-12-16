namespace PayLink.Api.Integrations.Billers.TopUpNet;

public sealed record TopUpNetCallback(string EventId, string TransactionReference,
    string Status, string? ProviderReference = null, string? ErrorCode = null);

public interface ITopUpNetCallbackSink
{
    Task<bool> HandleAsync(TopUpNetCallback callback, CancellationToken cancellationToken);
}

// Payment 2 replaces this logging sink with its payment-state transition handler.
public sealed class LoggingTopUpNetCallbackSink(ILogger<LoggingTopUpNetCallbackSink> logger)
    : ITopUpNetCallbackSink
{
    public Task<bool> HandleAsync(TopUpNetCallback callback, CancellationToken cancellationToken)
    {
        logger.LogInformation("TopUpNet callback received for {Reference}: {Status}. " +
            "Wire ITopUpNetCallbackSink to Person 2's payment workflow to change payment state.",
            callback.TransactionReference, callback.Status);
        return Task.FromResult(false);
    }
}
