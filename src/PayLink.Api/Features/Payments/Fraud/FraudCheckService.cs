namespace PayLink.Api.Features.Payments.Fraud;

public sealed class FraudCheckService
{
    private readonly IReadOnlyList<IFraudRule> _rules;
    public FraudCheckService(IEnumerable<IFraudRule> rules) => _rules = rules.ToList();
    public async Task<FraudDecision> CheckAsync(FraudContext context, CancellationToken cancellationToken)
    {
        foreach (var rule in _rules)
        {
            var result = await rule.CheckAsync(context, cancellationToken);
            if (!result.Allowed) return result;
        }
        return new FraudDecision(true);
    }
}
