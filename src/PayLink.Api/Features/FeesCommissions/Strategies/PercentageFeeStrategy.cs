using PayLink.Api.Features.FeesCommissions.DTOs;
using PayLink.Api.Features.FeesCommissions.Interfaces;
using PayLink.Api.Features.FeesCommissions.Models;

namespace PayLink.Api.Features.FeesCommissions.Strategies;

public sealed class PercentageFeeStrategy : IFeeStrategy
{
    private readonly FeeRulesOptions _options;

    public PercentageFeeStrategy(FeeRulesOptions options)
    {
        _options = options
            ?? throw new ArgumentNullException(nameof(options));
    }

    public string RuleName => "Mobile percentage fee";

    public bool CanHandle(FeeCalculationRequest request)
    {
        return request.ServiceType.Equals("Mobile",
            StringComparison.OrdinalIgnoreCase);
    }

    public decimal CalculateFee(FeeCalculationRequest request)
    {
        return Math.Max(
            request.BillAmount * _options.MobilePercentage,
            _options.MobileMinimumFee);
    }
}
