namespace PayLink.Api.Features.Payments.Fraud;

public sealed class PaymentFraudOptions
{
    public decimal MinimumSinglePaymentEgp { get; set; } = 5m;
    public decimal MaximumSinglePaymentEgp { get; set; } = 10000m;
    public decimal BasicDailyLimitEgp { get; set; } = 5000m;
    public decimal VerifiedDailyLimitEgp { get; set; } = 30000m;
    public int VelocityMaximumPayments { get; set; } = 5;
    public int VelocityWindowSeconds { get; set; } = 60;
    public int VelocityBlockMinutes { get; set; } = 10;
}
