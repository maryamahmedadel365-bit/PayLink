using PayLink.Api.Features.AccountsWallet.Enums;

namespace PayLink.Api.Features.AccountsWallet.Models;

public class TopUp
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public Guid WalletId { get; init; }

    public decimal Amount { get; init; }

    public TopUpSource Source { get; init; }

    public DateTime CreatedAt { get; init; }
        = DateTime.UtcNow;
}