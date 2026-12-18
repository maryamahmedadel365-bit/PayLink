namespace PayLink.Api.Features.Reconciliation.Models;

public sealed class SettlementRecordRow
{
    public Guid Id { get; set; }
    public Guid SettlementFileId { get; set; }
    public SettlementFile? SettlementFile { get; set; }
    public string PaymentReference { get; set; } = "";
    public string BillerCode { get; set; } = "";
    public string Status { get; set; } = "";
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "EGP";
    public string? BillerReference { get; set; }
    public DateTime SettledAt { get; set; }
}
