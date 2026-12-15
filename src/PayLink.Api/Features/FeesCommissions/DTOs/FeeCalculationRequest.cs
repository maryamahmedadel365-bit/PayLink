namespace PayLink.Api.Features.FeesCommissions.DTOs;

public sealed record FeeCalculationRequest(
    Guid BillerId,
    string ServiceType,
    decimal BillAmount);
