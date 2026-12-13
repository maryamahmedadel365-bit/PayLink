using PayLink.Api.Features.AccountsWallet.ValueObjects;
using Xunit;

namespace PayLink.Tests.AccountsWallet;

public class MoneyTests
{
    [Fact]
    public void Add_ShouldReturnCorrectTotal()
    {
        var bill = new Money(350m);
        var fee = new Money(2.50m);

        var result = bill.Add(fee);

        Assert.Equal(352.50m, result.Amount);
    }

    [Fact]
    public void Subtract_ShouldReturnCorrectBalance()
    {
        var balance = new Money(1000m);
        var payment = new Money(352.50m);

        var result = balance.Subtract(payment);

        Assert.Equal(647.50m, result.Amount);
    }

    [Fact]
    public void Multiply_ShouldCalculateCommission()
    {
        var fee = new Money(2.50m);

        var result = fee.Multiply(0.40m);

        Assert.Equal(1.00m, result.Amount);
    }

    [Fact]
    public void CompareTo_ShouldCompareAmounts()
    {
        var balance = new Money(1000m);
        var payment = new Money(350m);

        Assert.True(balance.CompareTo(payment) > 0);
    }

    [Fact]
    public void Constructor_ShouldRoundToTwoDecimals()
    {
        var money = new Money(10.125m);

        Assert.Equal(10.13m, money.Amount);
    }

    [Fact]
    public void Constructor_ShouldRejectUnsupportedCurrency()
    {
        Assert.Throws<ArgumentException>(
            () => new Money(100m, "USD"));
    }
}