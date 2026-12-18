namespace PayLink.Api.Features.Reporting.DTOs;

public sealed record DailyAggregateReport(
    DateTime StartUtc,
    DateTime EndUtc,
    IReadOnlyList<DailyBillerAggregate> Billers,
    int PaymentCount,
    decimal FeesEarned,
    decimal CommissionsPaid,
    int FailureCount);

public sealed record DailyBillerAggregate(
    string BillerCode,
    int PaymentCount,
    decimal FeesEarned,
    decimal CommissionsPaid,
    int FailureCount);
