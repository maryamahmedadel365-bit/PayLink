namespace PayLink.Api.Infrastructure.Messaging.Outbox;

public enum PaymentEventOutboxStatus
{
    Pending = 0,
    Processing = 1,
    Processed = 2,
    Failed = 3
}
