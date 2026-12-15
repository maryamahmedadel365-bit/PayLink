using PayLink.Api.Features.Payments.Enums;
using PayLink.Api.Features.Payments.States;
namespace PayLink.Api.Features.Payments.Models;

public class Payment
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Reference { get; private set; } = string.Empty;
    public Guid CustomerId { get; private set; }
    public Guid? AgentId { get; private set; }
    public Guid? AgentWalletId { get; private set; }
    public Guid ServiceId { get; private set; }
    public Guid WalletId { get; private set; }
    public string BillerCode { get; private set; } = string.Empty;
    public string BillerAccountRef { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public decimal Fee { get; private set; }
    public decimal Total { get; private set; }
    public PaymentStatus Status { get; private set; } = PaymentStatus.Initiated;
    public string? FailureReason { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

    private Payment() { }

    public Payment(Guid customerId, Guid? agentId, Guid? agentWalletId,
        Guid serviceId, Guid walletId,
        string billerCode, string billerAccountRef, decimal amount, decimal fee)
    {
        if (customerId == Guid.Empty || serviceId == Guid.Empty || walletId == Guid.Empty)
            throw new ArgumentException("Customer, service and wallet are required.");
        if (agentId.HasValue != agentWalletId.HasValue ||
            (agentId.HasValue && agentId.Value == Guid.Empty) ||
            (agentWalletId.HasValue && agentWalletId.Value == Guid.Empty))
        {
            throw new ArgumentException(
                "Agent and agent wallet must be supplied together.");
        }
        if (amount <= 0m || amount > 9999999999999999.99m || amount != decimal.Round(amount, 2))
            throw new ArgumentOutOfRangeException(nameof(amount), "Payment amount must be between 5 and 10,000 EGP.");
        if (fee < 0m || fee != decimal.Round(fee, 2))
            throw new ArgumentOutOfRangeException(nameof(fee), "Fee must be a non-negative two-decimal amount.");
        if (string.IsNullOrWhiteSpace(billerCode) || string.IsNullOrWhiteSpace(billerAccountRef))
            throw new ArgumentException("Biller code and account reference are required.");

        CustomerId = customerId;
        AgentId = agentId;
        AgentWalletId = agentWalletId;
        ServiceId = serviceId;
        WalletId = walletId;
        BillerCode = billerCode.Trim(); BillerAccountRef = billerAccountRef.Trim();
        Amount = amount; Fee = fee; Total = amount + fee;
        Reference = $"PL-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid():N}"[..28].ToUpperInvariant();
    }

    public PaymentStatus TransitionTo(PaymentStatus next, string? reason = null)
    {
        if (!PaymentStateFactory.From(Status).CanTransitionTo(next))
            throw new InvalidOperationException($"Illegal payment transition: {Status} -> {next}.");
        var previous = Status;
        Status = next;
        if (!string.IsNullOrWhiteSpace(reason))
            FailureReason = reason;
        UpdatedAt = DateTime.UtcNow;
        return previous;
    }
}
