namespace PayLink.Api.Features.Payments.Models;

public sealed class BillInquiry
{
    private BillInquiry() { }

    public BillInquiry(Guid customerId, Guid serviceId, string billerCode,
        string accountReference, decimal amount, decimal fee, string currency,
        DateTime createdAtUtc, DateTime expiresAtUtc, string? billerReference)
    {
        Id = Guid.NewGuid();
        CustomerId = customerId;
        ServiceId = serviceId;
        BillerCode = billerCode.Trim();
        AccountReference = accountReference.Trim();
        Amount = amount;
        Fee = fee;
        Total = amount + fee;
        Currency = currency.Trim().ToUpperInvariant();
        CreatedAtUtc = createdAtUtc;
        ExpiresAtUtc = expiresAtUtc;
        BillerReference = billerReference;
    }

    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public Guid ServiceId { get; private set; }
    public string BillerCode { get; private set; } = string.Empty;
    public string AccountReference { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public decimal Fee { get; private set; }
    public decimal Total { get; private set; }
    public string Currency { get; private set; } = "EGP";
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime ExpiresAtUtc { get; private set; }
    public string? BillerReference { get; private set; }
}
