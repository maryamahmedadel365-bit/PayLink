using PayLink.Api.Features.AccountsWallet.Enums;

namespace PayLink.Api.Features.AccountsWallet.DTOs;

public record AccountResponse(
    Guid Id,
    string Name,
    string Email,
    string Phone,
    string AccountType,
    Guid? WalletId,
    VerificationLevel? VerificationLevel,
    AccountStatus? Status,
    DateTime? BlockedUntil
);