namespace PayLink.Api.Features.BillerCatalog.Models;

public sealed class BillerCallbackReceipt
{
    public Guid Id { get; set; }
    public string EventId { get; set; } = "";
    public string TransactionReference { get; set; } = "";
    public string Status { get; set; } = "";
    public DateTime ReceivedAt { get; set; }
    public bool Processed { get; set; }
}
