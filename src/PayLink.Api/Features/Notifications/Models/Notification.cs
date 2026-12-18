namespace PayLink.Api.Features.Notifications.Models;

public sealed class Notification
{
    private Notification()
    {
    }

    public Notification(
        Guid eventId,
        Guid paymentId,
        Guid accountId,
        NotificationChannel channel,
        string recipient,
        string body)
    {
        if (eventId == Guid.Empty || paymentId == Guid.Empty || accountId == Guid.Empty)
        {
            throw new ArgumentException("Payment and account are required.");
        }

        if (string.IsNullOrWhiteSpace(recipient) || string.IsNullOrWhiteSpace(body))
        {
            throw new ArgumentException("Recipient and body are required.");
        }

        Id = Guid.NewGuid();
        EventId = eventId;
        PaymentId = paymentId;
        AccountId = accountId;
        Channel = channel;
        Recipient = recipient.Trim();
        Body = body.Trim();
        Status = NotificationStatus.Pending;
    }

    public Guid Id { get; private set; }
    public Guid EventId { get; private set; }
    public Guid PaymentId { get; private set; }
    public Guid AccountId { get; private set; }
    public NotificationChannel Channel { get; private set; }
    public string Recipient { get; private set; } = string.Empty;
    public string Body { get; private set; } = string.Empty;
    public NotificationStatus Status { get; private set; }
    public int Attempts { get; private set; }
    public int RetryAttempts { get; private set; }
    public DateTime? LastAttemptAtUtc { get; private set; }
    public DateTime? SentAtUtc { get; private set; }
    public DateTime? NextAttemptAtUtc { get; private set; }

    public void RecordAttempt(DateTime utcNow)
    {
        Attempts++;
        LastAttemptAtUtc = utcNow;
    }

    public void MarkSent(DateTime utcNow)
    {
        Status = NotificationStatus.Sent;
        SentAtUtc = utcNow;
    }

    public void MarkUndelivered()
    {
        Status = NotificationStatus.Undelivered;
        NextAttemptAtUtc = DateTime.UtcNow.AddSeconds(30);
    }

    public void ScheduleRetry(DateTime nextAttemptAtUtc)
    {
        RetryAttempts++;
        NextAttemptAtUtc = nextAttemptAtUtc;
    }

    public void MarkRetrySent(DateTime utcNow)
    {
        Status = NotificationStatus.Sent;
        SentAtUtc = utcNow;
        NextAttemptAtUtc = null;
    }
}
