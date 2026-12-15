using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PayLink.Api.Features.FeesCommissions.DTOs;
using PayLink.Api.Features.FeesCommissions.Interfaces;
using PayLink.Api.Infrastructure.Web;

namespace PayLink.Api.Features.FeesCommissions.Controllers;

[ApiController]
[LocalDemo]
[Authorize(Roles = "Customer,Agent")]
[Route("api/fees")]
public sealed class FeeController : ControllerBase
{
    private readonly IFeeCalculator _feeCalculator;

    public FeeController(IFeeCalculator feeCalculator)
    {
        _feeCalculator = feeCalculator;
    }

    [HttpPost("calculate")]
    public ActionResult<FeeCalculationResponse> Calculate(
        [FromBody] FeeCalculationRequest? request)
    {
        if (request == null)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid fee request.",
                Detail = "A request body is required.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        return Ok(_feeCalculator.Calculate(request));
    }
}
