using PayLink.Api.Features.FeesCommissions.DTOs;
using PayLink.Api.Features.FeesCommissions.Interfaces;
using PayLink.Api.Features.FeesCommissions.Models;
using PayLink.Api.Features.FeesCommissions.Services;
using PayLink.Api.Features.FeesCommissions.Strategies;

namespace PayLink.Tests.FeesCommissions;

public sealed class FeeCalculatorTests
{
    private readonly Guid _billerId = Guid.NewGuid();

    private IFeeCalculator CreateCalculator(
        FeeRulesOptions? options = null,
        DateTimeOffset? nowUtc = null)
    {
        var rules = options ?? new FeeRulesOptions();

        return new FeeCalculator(
            new IFeeStrategy[]
            {
                new FixedFeeStrategy(rules),
                new PercentageFeeStrategy(rules),
                new TieredFeeStrategy(rules)
            },
            rules,
            new FixedTimeProvider(nowUtc ?? DateTimeOffset.UtcNow));
    }

    [Theory]
    [InlineData("Electricity")]
    [InlineData("Water")]
    public void Fixed_services_use_two_fifty_fee(string serviceType)
    {
        var result = CreateCalculator().Calculate(
            new FeeCalculationRequest(
                _billerId, serviceType, 350.00m));

        Assert.Equal(2.50m, result.ServiceFee);
        Assert.Equal(352.50m, result.TotalAmount);
        Assert.Equal("EGP", result.Currency);
    }

    [Fact]
    public void Mobile_fee_uses_one_point_five_percent_and_a_one_egp_minimum()
    {
        var calculator = CreateCalculator();
        var result = calculator.Calculate(
            new FeeCalculationRequest(
                _billerId, "Mobile", 100.00m));

        Assert.Equal(1.50m, result.ServiceFee);

        var minimumResult = calculator.Calculate(
            new FeeCalculationRequest(
                _billerId, "Mobile", 10.00m));

        Assert.Equal(1.00m, minimumResult.ServiceFee);
    }

    [Fact]
    public void Internet_fee_uses_the_two_hundred_boundary()
    {
        var calculator = CreateCalculator();
        var lower = calculator.Calculate(
            new FeeCalculationRequest(
                _billerId, "Internet", 200.00m));
        var higher = calculator.Calculate(
            new FeeCalculationRequest(
                _billerId, "Internet", 200.01m));

        Assert.Equal(2.00m, lower.ServiceFee);
        Assert.Equal(4.00m, higher.ServiceFee);
    }

    [Fact]
    public void Promotion_overrides_the_normal_service_fee()
    {
        var options = new FeeRulesOptions
        {
            Promotion = new PromotionOptions
            {
                Enabled = true,
                BillerId = _billerId,
                StartsAtUtc = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
                EndsAtUtc = new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero)
            }
        };

        var result = CreateCalculator(
            options,
            new DateTimeOffset(2026, 12, 15, 0, 0, 0, TimeSpan.Zero))
            .Calculate(new FeeCalculationRequest(
                _billerId, "Electricity", 350.00m));

        Assert.Equal(0m, result.ServiceFee);
        Assert.Equal(350.00m, result.TotalAmount);
        Assert.Equal("Promotion fee", result.RuleApplied);
    }

    [Fact]
    public void Unknown_service_type_is_rejected()
    {
        Assert.Throws<InvalidOperationException>(() =>
            CreateCalculator().Calculate(
                new FeeCalculationRequest(
                    _billerId, "Unknown", 100.00m)));
    }

    [Fact]
    public void Invalid_bill_amount_is_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CreateCalculator().Calculate(
                new FeeCalculationRequest(
                    _billerId, "Water", 0m)));
    }

    [Fact]
    public void Promotion_does_not_apply_to_another_biller()
    {
        var now = new DateTimeOffset(
            2026, 12, 15, 0, 0, 0, TimeSpan.Zero);
        var options = new FeeRulesOptions
        {
            Promotion = new PromotionOptions
            {
                Enabled = true,
                BillerId = _billerId,
                StartsAtUtc = now.AddDays(-1),
                EndsAtUtc = now.AddDays(1)
            }
        };

        var result = CreateCalculator(options, now).Calculate(
            new FeeCalculationRequest(
                Guid.NewGuid(), "Electricity", 350.00m));

        Assert.Equal(2.50m, result.ServiceFee);
    }

    [Fact]
    public void Promotion_does_not_make_an_unknown_service_valid()
    {
        var now = new DateTimeOffset(
            2026, 12, 15, 0, 0, 0, TimeSpan.Zero);
        var options = new FeeRulesOptions
        {
            Promotion = new PromotionOptions
            {
                Enabled = true,
                BillerId = _billerId,
                StartsAtUtc = now.AddDays(-1),
                EndsAtUtc = now.AddDays(1)
            }
        };

        Assert.Throws<InvalidOperationException>(() =>
            CreateCalculator(options, now).Calculate(
                new FeeCalculationRequest(
                    _billerId, "Unknown", 100.00m)));
    }

    [Fact]
    public void Mobile_fee_uses_shared_away_from_zero_rounding()
    {
        var result = CreateCalculator().Calculate(
            new FeeCalculationRequest(
                _billerId, "Mobile", 235.00m));

        Assert.Equal(3.53m, result.ServiceFee);
    }

    [Fact]
    public void Configured_zero_fee_is_not_reported_as_a_promotion()
    {
        var options = new FeeRulesOptions
        {
            ElectricityWaterFixedFee = 0m
        };

        var result = CreateCalculator(options).Calculate(
            new FeeCalculationRequest(
                _billerId, "Electricity", 350.00m));

        Assert.Equal(0m, result.ServiceFee);
        Assert.Equal("Fixed fee", result.RuleApplied);
    }

    [Fact]
    public void Promotion_is_active_at_start_and_inactive_at_end()
    {
        var start = new DateTimeOffset(
            2026, 12, 15, 0, 0, 0, TimeSpan.Zero);
        var end = start.AddHours(1);
        var options = new FeeRulesOptions
        {
            Promotion = new PromotionOptions
            {
                Enabled = true,
                BillerId = _billerId,
                StartsAtUtc = start,
                EndsAtUtc = end
            }
        };

        var atStart = CreateCalculator(options, start).Calculate(
            new FeeCalculationRequest(
                _billerId, "Electricity", 100.00m));
        var atEnd = CreateCalculator(options, end).Calculate(
            new FeeCalculationRequest(
                _billerId, "Electricity", 100.00m));

        Assert.Equal(0m, atStart.ServiceFee);
        Assert.Equal(2.50m, atEnd.ServiceFee);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Blank_service_type_is_rejected(string serviceType)
    {
        Assert.Throws<ArgumentException>(() =>
            CreateCalculator().Calculate(
                new FeeCalculationRequest(
                    _billerId, serviceType, 100.00m)));
    }

    [Fact]
    public void Empty_biller_id_is_rejected()
    {
        Assert.Throws<ArgumentException>(() =>
            CreateCalculator().Calculate(
                new FeeCalculationRequest(
                    Guid.Empty, "Electricity", 100.00m)));
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _nowUtc;

        public FixedTimeProvider(DateTimeOffset nowUtc)
        {
            _nowUtc = nowUtc;
        }

        public override DateTimeOffset GetUtcNow()
        {
            return _nowUtc;
        }
    }
}
