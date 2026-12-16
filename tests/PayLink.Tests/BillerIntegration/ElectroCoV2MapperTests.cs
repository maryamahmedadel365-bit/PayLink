using PayLink.Api.Integrations.Billers.ElectroCo;

namespace PayLink.Tests.BillerIntegration;

public sealed class ElectroCoV2MapperTests
{
    [Theory]
    [InlineData(12.34, 1234L)]
    [InlineData(0.01, 1L)]
    [InlineData(10000.00, 1000000L)]
    public void Map_ConvertsEgpToPiasters(decimal egp, long expected)
    {
        var request = new ElectroCoV2Mapper().Map("PAY-1", "METER-9", egp);
        Assert.Equal(expected, request.AmountInPiasters);
        Assert.Equal("EGP", request.Currency);
        Assert.Equal("METER-9", request.MeterNumber);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1.001)]
    public void Map_RejectsInvalidMoney(decimal amount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ElectroCoV2Mapper().Map("PAY-1", "METER-9", amount));
    }

    [Fact]
    public void Sign_IsDeterministicAndChangesWhenPayloadChanges()
    {
        var mapper = new ElectroCoV2Mapper();
        var a = mapper.Map("PAY-1", "METER-9", 12.34m);
        var b = mapper.Map("PAY-1", "METER-9", 12.35m);
        Assert.Equal(mapper.Sign(a, "secret"), mapper.Sign(a, "secret"));
        Assert.NotEqual(mapper.Sign(a, "secret"), mapper.Sign(b, "secret"));
        Assert.Equal(64, mapper.Sign(a, "secret").Length);
    }
}
