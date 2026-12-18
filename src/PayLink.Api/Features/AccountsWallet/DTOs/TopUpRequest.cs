using PayLink.Api.Features.AccountsWallet.Enums;

namespace PayLink.Api.Features.AccountsWallet.DTOs;

public record TopUpRequest(
    decimal Amount,
    TopUpSource Source,
    Guid ReferenceId,
    string? CardNumber = null
);
