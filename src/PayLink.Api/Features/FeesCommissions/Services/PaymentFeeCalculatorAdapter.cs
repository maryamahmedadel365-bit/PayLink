using PayLink.Api.Features.FeesCommissions.DTOs;
using PayLink.Api.Features.FeesCommissions.Interfaces;

namespace PayLink.Api.Features.FeesCommissions.Services;

// Bridges the Payment Processing contract to the fee-rule contract without
// leaking fee strategies into the payment workflow.
public sealed class PaymentFeeCalculatorAdapter
    : PayLink.Api.Features.Payments.Contracts.IFeeCalculator
{
    private readonly IFeeCalculator _calculator;

    public PaymentFeeCalculatorAdapter(IFeeCalculator calculator)
    {
        ArgumentNullException.ThrowIfNull(calculator);
        _calculator = calculator;
    }

    public Task<decimal> CalculateAsync(
        Guid serviceId,
        string billerCode,
        decimal amount,
        DateTime at,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (serviceId == Guid.Empty)
        {
            throw new ArgumentException(
                "Service identity is required.",
                nameof(serviceId));
        }

        var serviceType = billerCode?.Trim().ToUpperInvariant() switch
        {
            "ELECTROCO" => "Electricity",
            "AQUACO" => "Water",
            "TOPUPNET" => "Mobile",
            "NETCO" => "Internet",
            _ => throw new InvalidOperationException(
                $"No fee mapping exists for biller '{billerCode}'.")
        };

        var result = _calculator.Calculate(
            new FeeCalculationRequest(serviceId, serviceType, amount));

        return Task.FromResult(result.ServiceFee);
    }
}
