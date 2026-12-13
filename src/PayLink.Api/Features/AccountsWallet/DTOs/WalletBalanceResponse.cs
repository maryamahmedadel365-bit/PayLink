namespace PayLink.Api.Features.AccountsWallet.DTOs;

public record WalletBalanceResponse(
    Guid WalletId,
    decimal AvailableBalance,
    decimal HeldBalance,
    string Currency
);