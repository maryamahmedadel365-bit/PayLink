using PayLink.Api.Features.Payments.Enums;
namespace PayLink.Api.Features.Payments.Contracts;

public sealed record BillerPaymentCommand(string PaymentReference, string AccountReference, decimal Amount, string Currency);
public sealed record BillerPaymentResult(BillerResultStatus Status, string? BillerReference = null,
    string? ErrorCode = null, string? Message = null);
public interface IBillerAdapter
{
    Task<BillerPaymentResult> PayAsync(BillerPaymentCommand command, CancellationToken cancellationToken);
    Task<BillerPaymentResult> QueryStatusAsync(string paymentReference, CancellationToken cancellationToken);
}
public interface IBillerAdapterFactory { IBillerAdapter GetAdapter(string billerCode); }
