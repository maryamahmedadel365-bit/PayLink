using PayLink.Api.Infrastructure.Messaging.Outbox;

namespace PayLink.Tests.Messaging;

public sealed class PaymentEventOutboxTests
{
    [Fact]
    public void Outbox_retries_failed_event_and_can_be_marked_processed()
    {
        var occurredAt = DateTime.UtcNow;
        var outbox = new PaymentEventOutbox(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "PaymentCompletedEvent",
            "{}",
            occurredAt);

        Assert.Equal(PaymentEventOutboxStatus.Pending, outbox.Status);
        outbox.MarkProcessing(occurredAt.AddSeconds(1));
        outbox.MarkFailed(occurredAt.AddSeconds(2), "temporary event-bus failure");

        Assert.Equal(PaymentEventOutboxStatus.Failed, outbox.Status);
        Assert.Equal(1, outbox.Attempts);
        Assert.Equal("temporary event-bus failure", outbox.LastError);
        Assert.True(outbox.NextAttemptAtUtc > occurredAt);

        outbox.MarkProcessing(occurredAt.AddMinutes(1));
        outbox.MarkProcessed(occurredAt.AddMinutes(1).AddSeconds(1));

        Assert.Equal(PaymentEventOutboxStatus.Processed, outbox.Status);
        Assert.NotNull(outbox.ProcessedAtUtc);
        Assert.Null(outbox.ClaimedAtUtc);
    }

    [Fact]
    public void Outbox_detects_a_stale_processing_claim()
    {
        var now = DateTime.UtcNow;
        var outbox = new PaymentEventOutbox(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "PaymentRefundedEvent",
            "{}",
            now.AddMinutes(-10));

        outbox.MarkProcessing(now.AddMinutes(-6));

        Assert.True(outbox.IsClaimStale(now));
    }
}
