using PayLink.Api.Features.FeesCommissions.DTOs;
using PayLink.Api.Features.FeesCommissions.Interfaces;
using PayLink.Api.Features.FeesCommissions.Services;

namespace PayLink.Tests.FeesCommissions;

public sealed class PaymentFeeCalculatorAdapterTests
{
    [Theory]
    [InlineData("ElectroCo", 2.50)]
    [InlineData("AquaCo", 2.50)]
    [InlineData("TopUpNet", 1.50)]
    [InlineData("NetCo", 2.00)]
    public async Task Maps_biller_code_to_the_member_four_fee_rule(
        string billerCode,
        decimal expectedFee)
    {
        var calculator = new PaymentFeeCalculatorAdapter(
            new FakeFeeCalculator());

        var fee = await calculator.CalculateAsync(
            Guid.NewGuid(),
            billerCode,
            100m,
            DateTime.UtcNow,
            CancellationToken.None);

        Assert.Equal(expectedFee, fee);
    }

    [Fact]
    public async Task Rejects_an_unmapped_biller_code()
    {
        var calculator = new PaymentFeeCalculatorAdapter(
            new FakeFeeCalculator());

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            calculator.CalculateAsync(
                Guid.NewGuid(),
                "UnknownCo",
                100m,
                DateTime.UtcNow,
                CancellationToken.None));

        Assert.Contains("UnknownCo", error.Message);
    }

    private sealed class FakeFeeCalculator : IFeeCalculator
    {
        public FeeCalculationResponse Calculate(
            FeeCalculationRequest request)
        {
            var fee = request.ServiceType switch
            {
                "Electricity" or "Water" => 2.50m,
                "Mobile" => 1.50m,
                "Internet" => 2.00m,
                _ => throw new InvalidOperationException()
            };

            return new FeeCalculationResponse(
                request.BillAmount,
                fee,
                request.BillAmount + fee,
                "EGP",
                "test");
        }
    }
}
