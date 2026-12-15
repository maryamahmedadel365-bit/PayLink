using PayLink.Api.Features.FeesCommissions.Models;

namespace PayLink.Tests.FeesCommissions;

public sealed class FeeRulesOptionsTests
{
    [Fact]
    public void Validate_accepts_default_rules()
    {
        var options = new FeeRulesOptions();

        options.Validate();
    }

    [Fact]
    public void Validate_rejects_an_enabled_incomplete_promotion()
    {
        var options = new FeeRulesOptions
        {
            Promotion = new PromotionOptions
            {
                Enabled = true
            }
        };

        Assert.Throws<InvalidOperationException>(options.Validate);
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(1.01)]
    public void Validate_rejects_an_invalid_commission_rate(
        decimal rate)
    {
        var options = new FeeRulesOptions
        {
            AgentCommissionRate = rate
        };

        Assert.Throws<InvalidOperationException>(options.Validate);
    }

    [Fact]
    public void Validate_rejects_an_upper_internet_fee_below_the_lower_fee()
    {
        var options = new FeeRulesOptions
        {
            InternetLowerFee = 4.00m,
            InternetUpperFee = 2.00m
        };

        Assert.Throws<InvalidOperationException>(options.Validate);
    }

    [Fact]
    public void Validate_rejects_money_values_with_more_than_two_decimals()
    {
        var options = new FeeRulesOptions
        {
            MobileMinimumFee = 1.001m
        };

        Assert.Throws<InvalidOperationException>(options.Validate);
    }

    [Fact]
    public void Validate_rejects_a_null_promotion_configuration()
    {
        var options = new FeeRulesOptions
        {
            Promotion = null!
        };

        Assert.Throws<InvalidOperationException>(options.Validate);
    }
}
