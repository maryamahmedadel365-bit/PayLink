namespace PayLink.Api.Features.Payments.Models;

public enum PaymentDispatchStatus
{
    Pending,
    Processing,
    Completed
}

public sealed class PaymentDispatch
{
    private PaymentDispatch()
    {
    }

    public PaymentDispatch(Guid paymentId, Guid actorId)
    {
        if (paymentId == Guid.Empty) throw new ArgumentException("Payment is required.", nameof(paymentId));
        if (actorId == Guid.Empty) throw new ArgumentException("Actor is required.", nameof(actorId));

        Id = Guid.NewGuid();
        PaymentId = paymentId;
        ActorId = actorId;
        CreatedAtUtc = DateTime.UtcNow;
        NextAttemptAtUtc = CreatedAtUtc;
    }

    public Guid Id { get; private set; }
    public Guid PaymentId { get; private set; }
    public Guid ActorId { get; private set; }
    public PaymentDispatchStatus Status { get; private set; } = PaymentDispatchStatus.Pending;
    public int Attempts { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime NextAttemptAtUtc { get; private set; }
    public DateTime? CompletedAtUtc { get; private set; }
    public DateTime? ClaimedAtUtc { get; private set; }
    public string? LastError { get; private set; }

    public void MarkCompleted(DateTime completedAtUtc)
    {
        Status = PaymentDispatchStatus.Completed;
        CompletedAtUtc = completedAtUtc;
        ClaimedAtUtc = null;
        LastError = null;
    }

    public void ScheduleRetry(DateTime nextAttemptAtUtc, string error)
    {
        Status = PaymentDispatchStatus.Pending;
        ClaimedAtUtc = null;
        Attempts++;
        NextAttemptAtUtc = nextAttemptAtUtc;
        LastError = error.Length > 2000 ? error[..2000] : error;
    }

    public void MarkProcessing(DateTime claimedAtUtc)
    {
        Status = PaymentDispatchStatus.Processing;
        ClaimedAtUtc = claimedAtUtc;
    }
}
