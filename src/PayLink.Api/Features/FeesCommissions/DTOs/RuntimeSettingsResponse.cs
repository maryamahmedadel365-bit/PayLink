namespace PayLink.Api.Features.FeesCommissions.DTOs;

public sealed record RuntimeSettingsResponse(
    decimal ElectricityWaterFixedFee,
    decimal MobilePercentage,
    decimal MobileMinimumFee,
    decimal AgentCommissionRate,
    decimal InternetThreshold,
    decimal InternetLowerFee,
    decimal InternetUpperFee,
    decimal BasicDailyLimitEgp,
    decimal VerifiedDailyLimitEgp,
    decimal MinimumSinglePaymentEgp,
    decimal MaximumSinglePaymentEgp);
