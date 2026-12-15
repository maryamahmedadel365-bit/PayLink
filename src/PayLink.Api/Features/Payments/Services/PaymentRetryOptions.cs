namespace PayLink.Api.Features.Payments.Services;

public sealed class PaymentRetryOptions
{
    public int[] UnknownRetryDelayMinutes { get; set; } = [1, 5, 15];
}
