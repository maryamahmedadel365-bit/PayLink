namespace PayLink.Api.Features.FeesCommissions.DTOs;

public sealed record FeeCalculationResponse(
    decimal BillAmount,
    decimal ServiceFee,
    decimal TotalAmount,
    string Currency,
    string RuleApplied);
