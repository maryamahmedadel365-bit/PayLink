using Microsoft.Extensions.Options;
namespace PayLink.Api.Features.Payments.Fraud;

public sealed class SinglePaymentLimitRule : IFraudRule
{
    private readonly PaymentFraudOptions _options;
    public SinglePaymentLimitRule(IOptions<PaymentFraudOptions> options) => _options = options.Value;
    public Task<FraudDecision> CheckAsync(FraudContext context, CancellationToken cancellationToken)
    {
        var allowed = context.Amount >= _options.MinimumSinglePaymentEgp &&
            context.Amount <= _options.MaximumSinglePaymentEgp;
        return Task.FromResult(allowed
            ? new FraudDecision(true)
            : new FraudDecision(false, $"Payment must be between {_options.MinimumSinglePaymentEgp:N2} and {_options.MaximumSinglePaymentEgp:N2} EGP."));
    }
}
