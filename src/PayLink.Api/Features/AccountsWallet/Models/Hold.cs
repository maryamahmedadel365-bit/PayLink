using PayLink.Api.Features.AccountsWallet.Enums;

namespace PayLink.Api.Features.AccountsWallet.Models;

public class Hold
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public Guid WalletId { get; init; }

    public Guid PaymentId { get; init; }

    public decimal Amount { get; init; }

    public HoldStatus Status { get; private set; }
        = HoldStatus.Active;

    public DateTime CreatedAt { get; init; }
        = DateTime.UtcNow;

    public void Capture()
    {
        if (Status != HoldStatus.Active)
        {
            throw new InvalidOperationException(
                "Only active holds can be captured.");
        }

        Status = HoldStatus.Captured;
    }

    public void Release()
    {
        if (Status != HoldStatus.Active)
        {
            throw new InvalidOperationException(
                "Only active holds can be released.");
        }

        Status = HoldStatus.Released;
    }
}