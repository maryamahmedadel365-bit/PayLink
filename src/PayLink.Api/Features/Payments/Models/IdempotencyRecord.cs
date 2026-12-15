namespace PayLink.Api.Features.Payments.Models;

public class IdempotencyRecord
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Key { get; private set; } = string.Empty;
    public string RequestHash { get; private set; } = string.Empty;
    public Guid PaymentId { get; private set; }
    public string ResponseSnapshot { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    private IdempotencyRecord() { }
    public void UpdateResponse(string response) => ResponseSnapshot = response;
    public IdempotencyRecord(string key, string hash, Guid paymentId, string response)
    { Key = key; RequestHash = hash; PaymentId = paymentId; ResponseSnapshot = response; }
}
