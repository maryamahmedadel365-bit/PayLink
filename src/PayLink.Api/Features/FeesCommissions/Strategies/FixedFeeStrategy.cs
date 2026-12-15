using PayLink.Api.Features.FeesCommissions.DTOs;
using PayLink.Api.Features.FeesCommissions.Interfaces;
using PayLink.Api.Features.FeesCommissions.Models;

namespace PayLink.Api.Features.FeesCommissions.Strategies;

public sealed class FixedFeeStrategy : IFeeStrategy
{
    private readonly FeeRulesOptions _options;

    public FixedFeeStrategy(FeeRulesOptions options)
    {
        _options = options
            ?? throw new ArgumentNullException(nameof(options));
    }

    public string RuleName => "Fixed fee";

    public bool CanHandle(FeeCalculationRequest request)
    {
        return request.ServiceType.Equals("Electricity",
                   StringComparison.OrdinalIgnoreCase)
            || request.ServiceType.Equals("Water",
                   StringComparison.OrdinalIgnoreCase);
    }

    public decimal CalculateFee(FeeCalculationRequest request)
    {
        return _options.ElectricityWaterFixedFee;
    }
}
