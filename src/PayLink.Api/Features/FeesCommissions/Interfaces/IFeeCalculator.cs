using PayLink.Api.Features.FeesCommissions.DTOs;

namespace PayLink.Api.Features.FeesCommissions.Interfaces;

public interface IFeeCalculator
{
    FeeCalculationResponse Calculate(FeeCalculationRequest request);
}
