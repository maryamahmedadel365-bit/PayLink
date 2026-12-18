namespace PayLink.Api.Features.Payments.Services;

public sealed class PaymentDispatchOptions
{
    public const string SectionName = "PayLink:Payments:Dispatch";

    public int BatchSize { get; set; } = 32;
    public int MaxConcurrency { get; set; } = 8;
    public int PollIntervalMilliseconds { get; set; } = 100;

    public void Validate()
    {
        if (BatchSize < 1) throw new InvalidOperationException("Dispatch batch size must be positive.");
        if (MaxConcurrency < 1) throw new InvalidOperationException("Dispatch concurrency must be positive.");
        if (PollIntervalMilliseconds < 10)
            throw new InvalidOperationException("Dispatch poll interval must be at least 10 milliseconds.");
    }
}
