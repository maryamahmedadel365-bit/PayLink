namespace PayLink.Api.Infrastructure.Messaging.Events;

// Published after a failed biller outcome has released the customer's hold.
public sealed record PaymentRefundedEvent(
    Guid EventId,
    Guid PaymentId,
    string PaymentReference,
    Guid CustomerId,
    string Reason,
    DateTimeOffset OccurredAt,
    int Version);
