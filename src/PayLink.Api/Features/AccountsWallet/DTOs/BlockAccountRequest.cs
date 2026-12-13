namespace PayLink.Api.Features.AccountsWallet.DTOs;

public record BlockAccountRequest(
    string Reason,
    DateTime? BlockedUntil = null
);