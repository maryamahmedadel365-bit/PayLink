namespace PayLink.Api.Features.Notifications.Services;

public sealed class MessageTemplateRenderer
{
    public string RenderPaymentCompleted(string paymentReference) =>
        $"PayLink payment {paymentReference} completed successfully.";

    public string RenderPaymentRefunded(
        string paymentReference,
        string reason) =>
        $"PayLink payment {paymentReference} failed and your funds were returned. Reason: {reason}";
}
