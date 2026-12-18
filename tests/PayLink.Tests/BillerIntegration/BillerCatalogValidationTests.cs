using PayLink.Api.Features.BillerCatalog.Models;
using PayLink.Api.Features.BillerCatalog.Services;

namespace PayLink.Tests.BillerIntegration;

public sealed class BillerCatalogValidationTests
{
    [Theory]
    [InlineData(5, 10000)]
    [InlineData(0.50, 2.00)]
    public void ValidateAmounts_AcceptsValidBounds(decimal min, decimal max) =>
        BillerCatalogService.ValidateAmounts(min, max);

    [Theory]
    [InlineData(-1, 10)]
    [InlineData(10, 5)]
    [InlineData(1, 0)]
    [InlineData(1.001, 2)]
    public void ValidateAmounts_RejectsInvalidBounds(decimal min, decimal max) =>
        Assert.Throws<ArgumentException>(() => BillerCatalogService.ValidateAmounts(min, max));

    [Fact]
    public void ValidateInput_ReportsMissingAndMalformedFields()
    {
        var service = new BillerService
        {
            InputFields =
            [
                new BillerInputField { Name = "meter", Label = "Meter number", IsRequired = true, ValidationPattern = "^[0-9]{6}$" }
            ]
        };
        var errors = BillerCatalogService.ValidateInput(service, new Dictionary<string, string> { ["meter"] = "abc" });
        Assert.Single(errors);
        Assert.Contains("invalid format", errors[0]);
    }
}
