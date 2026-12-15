using PayLink.Api.Features.FeesCommissions.DTOs;
using PayLink.Api.Features.FeesCommissions.Interfaces;
using PayLink.Api.Features.FeesCommissions.Models;

namespace PayLink.Api.Features.FeesCommissions.Strategies;

public sealed class TieredFeeStrategy : IFeeStrategy
{
    private readonly FeeRulesOptions _options;

    public TieredFeeStrategy(FeeRulesOptions options)
    {
        _options = options
            ?? throw new ArgumentNullException(nameof(options));
    }

    public string RuleName => "Internet tiered fee";

    public bool CanHandle(FeeCalculationRequest request)
    {
        return request.ServiceType.Equals("Internet",
            StringComparison.OrdinalIgnoreCase);
    }

    public decimal CalculateFee(FeeCalculationRequest request)
    {
        return request.BillAmount <= _options.InternetThreshold
            ? _options.InternetLowerFee
            : _options.InternetUpperFee;
    }
}
