namespace PayLink.Api.Features.AccountsWallet.Models;

public class Wallet
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public Guid AccountId { get; init; }

    public string Currency { get; init; } = "EGP";
}