namespace PayLink.Api.Infrastructure.Messaging.Outbox;

public sealed class PaymentEventOutbox
{
    private PaymentEventOutbox()
    {
    }

    public PaymentEventOutbox(
        Guid eventId,
        Guid paymentId,
        string eventType,
        string payload,
        DateTime occurredAtUtc)
    {
        if (eventId == Guid.Empty || paymentId == Guid.Empty)
            throw new ArgumentException("Event and payment are required.");
        if (string.IsNullOrWhiteSpace(eventType) || string.IsNullOrWhiteSpace(payload))
            throw new ArgumentException("Event type and payload are required.");
        if (occurredAtUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Event time must be UTC.");

        Id = Guid.NewGuid();
        EventId = eventId;
        PaymentId = paymentId;
        EventType = eventType.Trim();
        Payload = payload;
        OccurredAtUtc = occurredAtUtc;
        Status = PaymentEventOutboxStatus.Pending;
        NextAttemptAtUtc = occurredAtUtc;
    }

    public Guid Id { get; private set; }
    public Guid EventId { get; private set; }
    public Guid PaymentId { get; private set; }
    public string EventType { get; private set; } = string.Empty;
    public string Payload { get; private set; } = string.Empty;
    public DateTime OccurredAtUtc { get; private set; }
    public PaymentEventOutboxStatus Status { get; private set; }
    public int Attempts { get; private set; }
    public DateTime NextAttemptAtUtc { get; private set; }
    public DateTime? ClaimedAtUtc { get; private set; }
    public DateTime? ProcessedAtUtc { get; private set; }
    public string? LastError { get; private set; }

    public void MarkProcessing(DateTime utcNow)
    {
        Status = PaymentEventOutboxStatus.Processing;
        ClaimedAtUtc = utcNow;
        Attempts++;
        LastError = null;
    }

    public void MarkProcessed(DateTime utcNow)
    {
        Status = PaymentEventOutboxStatus.Processed;
        ProcessedAtUtc = utcNow;
        ClaimedAtUtc = null;
        LastError = null;
    }

    public void MarkFailed(DateTime utcNow, string error)
    {
        Status = PaymentEventOutboxStatus.Failed;
        ClaimedAtUtc = null;
        NextAttemptAtUtc = utcNow.AddSeconds(Math.Min(300, 10 * Math.Max(1, Attempts)));
        LastError = error[..Math.Min(error.Length, 2000)];
    }

    public bool IsClaimStale(DateTime utcNow) =>
        Status == PaymentEventOutboxStatus.Processing &&
        ClaimedAtUtc <= utcNow.AddMinutes(-5);
}
