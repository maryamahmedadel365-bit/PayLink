namespace PayLink.Api.Infrastructure.Messaging.Events;

// Published by Payment Processing only after the completed payment and wallet
// capture have been committed. This is an internal event contract, not an HTTP
// request model.
public sealed record PaymentCompletedEvent(
    Guid EventId,
    Guid PaymentId,
    string PaymentReference,
    Guid CustomerId,
    Guid? AgentId,
    Guid? AgentWalletId,
    decimal ServiceFee,
    string Currency,
    DateTimeOffset OccurredAt,
    int Version);
