using Xunit;

namespace PayLink.Tests;

public class MoneyTests
{
    [Fact]
    public void BillAmountPlusFee_ReturnsCorrectTotal()
    {
        decimal amount = 350.00m;
        decimal fee = 2.50m;

        decimal total = amount + fee;

        Assert.Equal(352.50m, total);
    }
}
