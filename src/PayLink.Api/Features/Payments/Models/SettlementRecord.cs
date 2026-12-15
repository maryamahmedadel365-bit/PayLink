namespace PayLink.Api.Features.Payments.Models;

public class SettlementRecord
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string PaymentReference { get; private set; } = string.Empty;
    public string BillerReference { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public string Status { get; private set; } = string.Empty;
    public DateOnly SettlementDate { get; private set; }
    public DateTime ImportedAt { get; private set; } = DateTime.UtcNow;
    private SettlementRecord() { }
    public SettlementRecord(string paymentReference, string billerReference, decimal amount,
        string status, DateOnly settlementDate)
    {
        PaymentReference = paymentReference.Trim();
        BillerReference = billerReference.Trim();
        Amount = amount;
        Status = status.Trim().ToUpperInvariant();
        SettlementDate = settlementDate;
    }
}
