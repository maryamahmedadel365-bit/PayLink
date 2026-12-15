using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PayLink.Api.Features.AccountsWallet.DTOs;
using PayLink.Api.Features.AccountsWallet.Interfaces;
using PayLink.Api.Features.AccountsWallet.Models;
using Microsoft.AspNetCore.RateLimiting;
using PayLink.Api.Infrastructure.Web;
namespace PayLink.Api.Features.AccountsWallet.Controllers;

[ApiController]
[LocalDemo]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAccountService _accounts;

    public AuthController(IAccountService accounts)
    {
        _accounts = accounts;
    }

    [AllowAnonymous]
    [HttpPost("login")]
    [EnableRateLimiting("local-login")]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request)
    {
        var account = await _accounts
            .AuthenticateAsync(request);

        if (account == null)
        {
            return Unauthorized(new
            {
                message = "Invalid email or password."
            });
        }

        var role = account switch
        {
            Customer => "Customer",
            Agent => "Agent",
            StaffUser staff => staff.Role.ToString(),
            _ => "Unknown"
        };

        var claims = new[]
        {
            new Claim(
                ClaimTypes.NameIdentifier,
                account.Id.ToString()),

            new Claim(
                ClaimTypes.Name,
                account.Name),

            new Claim(
                ClaimTypes.Role,
                role)
        };

        var identity = new ClaimsIdentity(
            claims,
            BearerTokenDefaults.AuthenticationScheme);

        var principal = new ClaimsPrincipal(identity);

        return SignIn(
            principal,
            BearerTokenDefaults.AuthenticationScheme);
    }
}
