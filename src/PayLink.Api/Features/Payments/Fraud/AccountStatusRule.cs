using PayLink.Api.Features.AccountsWallet.Enums;
namespace PayLink.Api.Features.Payments.Fraud;

public sealed class AccountStatusRule : IFraudRule
{
    public Task<FraudDecision> CheckAsync(FraudContext context, CancellationToken cancellationToken)
    {
        var blocked = context.Account.Status == AccountStatus.Blocked &&
            (!context.Account.BlockedUntil.HasValue || context.Account.BlockedUntil > context.Now);
        return Task.FromResult(blocked
            ? new FraudDecision(false, "Customer account is blocked.")
            : new FraudDecision(true));
    }
}
