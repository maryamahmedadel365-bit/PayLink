namespace PayLink.Api.Features.Reconciliation.Models;

public sealed record SettlementRecord(string PaymentReference, string BillerCode,
    string Status, decimal Amount, string Currency, string? BillerReference,
    DateTime SettledAt);
