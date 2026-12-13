namespace PayLink.Api.Features.AccountsWallet.DTOs;

public record RegisterRequest(
    string Name,
    string Email,
    string Phone,
    string Password
);