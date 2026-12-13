using PayLink.Api.Features.AccountsWallet.Enums;

namespace PayLink.Api.Features.AccountsWallet.Models;

public class LedgerEntry
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public Guid WalletId { get; init; }

    public Guid? PaymentId { get; init; }

    public Guid ReferenceId { get; init; }

    public LedgerEntryType Type { get; init; }

    public BalanceBucket Bucket { get; init; }

    public decimal Amount { get; init; }

    public string Reason { get; init; }
        = string.Empty;

    public DateTime CreatedAt { get; init; }
        = DateTime.UtcNow;
}