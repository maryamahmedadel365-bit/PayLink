namespace PayLink.Api.Features.AccountsWallet.DTOs;

public record LoginRequest(
    string Email,
    string Password
);