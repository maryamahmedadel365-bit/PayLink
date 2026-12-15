using PayLink.Api.Features.Payments.Enums;
namespace PayLink.Api.Features.Payments.Models;

public class PaymentTransition
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid PaymentId { get; private set; }
    public PaymentStatus? FromStatus { get; private set; }
    public PaymentStatus ToStatus { get; private set; }
    public string Event { get; private set; } = string.Empty;
    public DateTime At { get; private set; } = DateTime.UtcNow;
    private PaymentTransition() { }
    public PaymentTransition(Guid paymentId, PaymentStatus? from, PaymentStatus to, string @event)
    { PaymentId = paymentId; FromStatus = from; ToStatus = to; Event = @event; }
}
