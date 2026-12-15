namespace PayLink.Api.Features.FeesCommissions.Models;

public sealed class CommissionRecord
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public Guid PaymentId { get; init; }

    public Guid AgentWalletId { get; init; }

    public Guid ActorId { get; init; }

    public Guid EventId { get; init; }

    public string PaymentReference { get; init; } = string.Empty;

    public decimal ServiceFee { get; init; }

    public decimal CommissionAmount { get; init; }

    public string Currency { get; init; } = "EGP";

    public CommissionRecordStatus Status { get; private set; }

    public DateTime CreatedAtUtc { get; init; } = DateTime.UtcNow;

    public DateTime? CreditedAtUtc { get; private set; }

    public DateTime? FailedAtUtc { get; private set; }

    public string? FailureReason { get; private set; }

    public void MarkCredited(DateTime utcNow)
    {
        Status = CommissionRecordStatus.Credited;
        CreditedAtUtc = utcNow;
        FailureReason = null;
    }

    public void MarkFailed(DateTime utcNow, string reason)
    {
        Status = CommissionRecordStatus.Failed;
        FailedAtUtc = utcNow;
        FailureReason = reason;
    }
}
