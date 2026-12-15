namespace PayLink.Api.Features.Payments.Models;

public class ReconciliationDifference
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ReportId { get; private set; }
    public Guid? PaymentId { get; private set; }
    public string Type { get; private set; } = string.Empty;
    public string PayLinkStatus { get; private set; } = string.Empty;
    public string BillerStatus { get; private set; } = string.Empty;
    public string ReviewStatus { get; private set; } = "OPEN";
    public string PaymentReference { get; private set; } = string.Empty;
    private ReconciliationDifference() { }
    public ReconciliationDifference(Guid reportId, Guid? paymentId, string reference,
        string type, string payLinkStatus, string billerStatus)
    {
        ReportId = reportId; PaymentId = paymentId; PaymentReference = reference; Type = type;
        PayLinkStatus = payLinkStatus; BillerStatus = billerStatus;
    }
}
