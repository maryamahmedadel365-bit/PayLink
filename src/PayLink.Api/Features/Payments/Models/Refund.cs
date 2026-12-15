namespace PayLink.Api.Features.Payments.Models;

public class Refund
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid PaymentId { get; private set; }
    public decimal Amount { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public string Status { get; private set; } = "DONE";
    public DateTime RequestedAt { get; private set; } = DateTime.UtcNow;
    private Refund() { }
    public Refund(Guid paymentId, decimal amount, string reason)
    { PaymentId = paymentId; Amount = amount; Reason = reason; }
}
