namespace PayLink.Api.Features.AccountsWallet.Services;

public sealed record CardAuthorizationResult(bool Approved, string? Reason = null);

public interface ICardAuthorizationService
{
    Task<CardAuthorizationResult> AuthorizeAsync(decimal amount, string? cardNumber,
        CancellationToken cancellationToken);
}

/// <summary>Deterministic local card simulator. Cards ending in 0 are declined.</summary>
public sealed class SimulatedCardAuthorizationService : ICardAuthorizationService
{
    public Task<CardAuthorizationResult> AuthorizeAsync(decimal amount, string? cardNumber,
        CancellationToken cancellationToken)
    {
        if (amount <= 0m)
            return Task.FromResult(new CardAuthorizationResult(false, "Card amount must be positive."));

        var normalized = cardNumber?.Replace(" ", "", StringComparison.Ordinal) ?? "";
        if (normalized.Length > 0 && (!normalized.All(char.IsDigit) || normalized.Length is < 12 or > 19))
            return Task.FromResult(new CardAuthorizationResult(false, "The simulated card number is invalid."));
        if (normalized.EndsWith('0'))
            return Task.FromResult(new CardAuthorizationResult(false, "The simulated card was declined."));

        return Task.FromResult(new CardAuthorizationResult(true));
    }
}
