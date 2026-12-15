using PayLink.Api.Features.FeesCommissions.DTOs;
using PayLink.Api.Features.FeesCommissions.Interfaces;
using PayLink.Api.Features.FeesCommissions.Models;

namespace PayLink.Api.Features.FeesCommissions.Services;

public sealed class FeeCalculator : IFeeCalculator
{
    private const string Currency = "EGP";
    private readonly IReadOnlyCollection<IFeeStrategy> _strategies;
    private readonly FeeRulesOptions _options;
    private readonly TimeProvider _timeProvider;

    public FeeCalculator(
        IEnumerable<IFeeStrategy> strategies,
        FeeRulesOptions options,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(strategies);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _strategies = strategies.ToArray();
        _options = options;
        _timeProvider = timeProvider;
        _options.Validate();
    }

    public FeeCalculationResponse Calculate(
        FeeCalculationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.BillerId == Guid.Empty ||
            string.IsNullOrWhiteSpace(request.ServiceType))
        {
            throw new ArgumentException(
                "Biller, service, and service type are required.",
                nameof(request));
        }

        if (request.BillAmount <= 0m ||
            request.BillAmount != decimal.Round(request.BillAmount, 2))
        {
            throw new ArgumentOutOfRangeException(
                nameof(request),
                "Bill amount must be a positive value with at most two decimals.");
        }

        var strategy = _strategies.SingleOrDefault(
            candidate => candidate.CanHandle(request));

        if (strategy == null)
        {
            throw new InvalidOperationException(
                $"No fee rule exists for service type '{request.ServiceType}'.");
        }

        var promotionApplied = _options.Promotion.IsActive(
            request.BillerId,
            _timeProvider.GetUtcNow());

        var fee = promotionApplied
            ? 0m
            : decimal.Round(
                strategy.CalculateFee(request),
                2,
                MidpointRounding.AwayFromZero);

        var ruleApplied = promotionApplied
            ? "Promotion fee"
            : strategy.RuleName;

        return new FeeCalculationResponse(
            request.BillAmount,
            fee,
            request.BillAmount + fee,
            Currency,
            ruleApplied);
    }
}
