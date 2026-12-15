using Microsoft.AspNetCore.Mvc;
using PayLink.Api.Features.FeesCommissions.Controllers;
using PayLink.Api.Features.FeesCommissions.DTOs;
using PayLink.Api.Features.FeesCommissions.Interfaces;

namespace PayLink.Tests.FeesCommissions;

public sealed class FeeControllerTests
{
    [Fact]
    public void Calculate_returns_bad_request_for_missing_body()
    {
        var controller = new FeeController(
            new FakeFeeCalculator());

        var result = controller.Calculate(null);

        var response = Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal(400, response.StatusCode);
    }

    [Fact]
    public void Calculate_returns_ok_for_a_valid_result()
    {
        var expected = new FeeCalculationResponse(
            100.00m,
            2.50m,
            102.50m,
            "EGP",
            "Fixed fee");
        var controller = new FeeController(
            new FakeFeeCalculator { Response = expected });

        var result = controller.Calculate(CreateRequest());

        var response = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(expected, response.Value);
    }

    private static FeeCalculationRequest CreateRequest()
    {
        return new FeeCalculationRequest(
            Guid.NewGuid(),
            "Electricity",
            100.00m);
    }

    private sealed class FakeFeeCalculator : IFeeCalculator
    {
        public FeeCalculationResponse? Response { get; init; }

        public FeeCalculationResponse Calculate(
            FeeCalculationRequest request)
        {
            return Response!;
        }
    }
}
