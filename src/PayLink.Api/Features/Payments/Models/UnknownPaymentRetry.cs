namespace PayLink.Api.Features.Payments.Models;

public class UnknownPaymentRetry
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid PaymentId { get; private set; }
    public int Attempts { get; private set; }
    public DateTime NextAttemptAt { get; private set; }
    public bool Exhausted { get; private set; }
    private UnknownPaymentRetry() { }
    public UnknownPaymentRetry(Guid paymentId, int firstDelayMinutes)
    {
        if (firstDelayMinutes < 1) throw new ArgumentOutOfRangeException(nameof(firstDelayMinutes));
        PaymentId = paymentId;
        NextAttemptAt = DateTime.UtcNow.AddMinutes(firstDelayMinutes);
    }
    public void RecordAttempt(IReadOnlyList<int> delayMinutes)
    {
        Attempts++;
        if (Attempts >= delayMinutes.Count) { Exhausted = true; return; }
        NextAttemptAt = DateTime.UtcNow.AddMinutes(delayMinutes[Attempts]);
    }
}
