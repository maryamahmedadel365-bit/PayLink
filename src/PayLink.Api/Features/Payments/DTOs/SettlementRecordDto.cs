namespace PayLink.Api.Features.Payments.DTOs;

public sealed record SettlementRecordDto(string PaymentReference, string BillerReference,
    decimal Amount, string Status, DateOnly SettlementDate);
