using PayLink.Api.Features.FeesCommissions.DTOs;

namespace PayLink.Api.Features.FeesCommissions.Interfaces;

public interface IFeeStrategy
{
    bool CanHandle(FeeCalculationRequest request);

    decimal CalculateFee(FeeCalculationRequest request);

    string RuleName { get; }
}
