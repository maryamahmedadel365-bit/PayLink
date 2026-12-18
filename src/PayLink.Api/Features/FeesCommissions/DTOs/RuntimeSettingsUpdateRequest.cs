namespace PayLink.Api.Features.FeesCommissions.DTOs;

public sealed record RuntimeSettingsUpdateRequest(
    decimal? ElectricityWaterFixedFee = null,
    decimal? MobilePercentage = null,
    decimal? MobileMinimumFee = null,
    decimal? AgentCommissionRate = null,
    decimal? InternetThreshold = null,
    decimal? InternetLowerFee = null,
    decimal? InternetUpperFee = null,
    decimal? BasicDailyLimitEgp = null,
    decimal? VerifiedDailyLimitEgp = null,
    decimal? MinimumSinglePaymentEgp = null,
    decimal? MaximumSinglePaymentEgp = null);
