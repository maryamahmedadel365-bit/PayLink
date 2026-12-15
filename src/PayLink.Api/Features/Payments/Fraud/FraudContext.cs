using PayLink.Api.Features.AccountsWallet.DTOs;
namespace PayLink.Api.Features.Payments.Fraud;

public sealed record FraudContext(Guid CustomerId, decimal Amount, AccountResponse Account,
    DateTime Now, Guid ActorId);
public sealed record FraudDecision(bool Allowed, string? Reason = null);
public interface IFraudRule
{
    Task<FraudDecision> CheckAsync(FraudContext context, CancellationToken cancellationToken);
}
