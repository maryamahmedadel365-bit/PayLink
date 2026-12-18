namespace PayLink.Api.Features.Payments.Models;

public enum RefundRequestStatus
{
    Pending,
    Approved,
    Rejected
}

public sealed class PaymentRefundRequest
{
    private PaymentRefundRequest() { }

    public PaymentRefundRequest(Guid paymentId, Guid customerId, decimal amount, string reason)
    {
        if (paymentId == Guid.Empty || customerId == Guid.Empty || amount <= 0m ||
            amount != decimal.Round(amount, 2) || string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Payment, customer, amount and reason are required.");
        Id = Guid.NewGuid();
        PaymentId = paymentId;
        CustomerId = customerId;
        Amount = amount;
        Reason = reason.Trim();
        RequestedAtUtc = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }
    public Guid PaymentId { get; private set; }
    public Guid CustomerId { get; private set; }
    public decimal Amount { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public RefundRequestStatus Status { get; private set; } = RefundRequestStatus.Pending;
    public DateTime RequestedAtUtc { get; private set; }
    public DateTime? DecidedAtUtc { get; private set; }
    public Guid? DecidedBy { get; private set; }

    public void Approve(Guid actorId)
    {
        EnsurePending();
        Status = RefundRequestStatus.Approved;
        DecidedBy = actorId;
        DecidedAtUtc = DateTime.UtcNow;
    }

    public void Reject(Guid actorId)
    {
        EnsurePending();
        Status = RefundRequestStatus.Rejected;
        DecidedBy = actorId;
        DecidedAtUtc = DateTime.UtcNow;
    }

    private void EnsurePending()
    {
        if (Status != RefundRequestStatus.Pending)
            throw new InvalidOperationException("Refund request has already been decided.");
    }
}
