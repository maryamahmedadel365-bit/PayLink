using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PayLink.Api.Infrastructure.Persistence;
using PayLink.Api.Features.BillerCatalog.Models;

namespace PayLink.Tests;

public sealed class ApiHostIntegrationTests : IClassFixture<PayLinkApiFactory>
{
    private readonly HttpClient _client;
    private readonly PayLinkApiFactory _factory;

    public ApiHostIntegrationTests(PayLinkApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task HealthEndpoint_ReturnsOk()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task SwaggerEndpoint_ReturnsDocumentedApi()
    {
        var response = await _client.GetAsync("/swagger/v1/swagger.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var document = await response.Content.ReadFromJsonAsync<SwaggerDocument>();
        Assert.NotNull(document);
        Assert.Contains("/api/payments", document!.Paths.Keys);
    }

    [Fact]
    public async Task PublicBillerCatalog_ReturnsSeededBillers()
    {
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PayLinkDbContext>();
            var biller = new Biller
            {
                Id = Guid.NewGuid(),
                Code = "TESTBILLER",
                Name = "Test Biller",
                Category = "Test",
                Protocol = "REST_JSON",
                Services =
                [
                    new BillerService
                    {
                        Id = Guid.NewGuid(),
                        Code = "TEST_SERVICE",
                        Name = "Test service",
                        MinimumAmount = 1m,
                        MaximumAmount = 100m,
                        InputFields =
                        [
                            new BillerInputField
                            {
                                Id = Guid.NewGuid(),
                                Name = "accountReference",
                                Label = "Account reference"
                            }
                        ]
                    }
                ]
            };
            db.Billers.Add(biller);
            await db.SaveChangesAsync();
        }

        var response = await _client.GetAsync("/api/billers");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var billers = await response.Content.ReadFromJsonAsync<List<BillerSummary>>();
        Assert.NotNull(billers);
        Assert.Equal(4, billers!.Count);
        Assert.Contains(billers, x => x.Code == "ELECTROCO");
        Assert.Contains(billers, x => x.Code == "TESTBILLER");
    }

    [Fact]
    public async Task AnonymousPaymentRequest_ReturnsUnauthorized()
    {
        var response = await _client.PostAsJsonAsync("/api/payments", new { });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CustomerRole_CannotCreateBiller()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/billers")
        {
            Content = JsonContent.Create(new
            {
                code = "TESTBILLER",
                name = "Test Biller",
                category = "Test",
                protocol = "REST"
            })
        };
        request.Headers.Add(TestAuthenticationHandler.RoleHeader, "Customer");

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private sealed record SwaggerDocument(Dictionary<string, object> Paths);
    private sealed record BillerSummary(string Code);
}

public sealed class PayLinkApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"api-host-{Guid.NewGuid():N}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["PayLink:ApplyMigrations"] = "false",
                ["PayLink:BootstrapLocalAdmin"] = "false",
                ["PayLink:EnableLocalDemo"] = "true"
            }));

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<Microsoft.EntityFrameworkCore.Infrastructure
                .IDbContextOptionsConfiguration<PayLinkDbContext>>();
            services.RemoveAll<DbContextOptions<PayLinkDbContext>>();
            services.RemoveAll<PayLinkDbContext>();
            services.AddDbContext<PayLinkDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName));

            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = TestAuthenticationHandler.TestScheme;
                options.DefaultChallengeScheme = TestAuthenticationHandler.TestScheme;
            }).AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(
                TestAuthenticationHandler.TestScheme, _ => { });
        });
    }
}

public sealed class TestAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    System.Text.Encodings.Web.UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string TestScheme = "PayLinkTest";
    public const string RoleHeader = "X-Test-Role";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(RoleHeader, out var role) ||
            string.IsNullOrWhiteSpace(role))
            return Task.FromResult(AuthenticateResult.NoResult());

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.Role, role.ToString())
        };
        var identity = new ClaimsIdentity(claims, TestScheme);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, TestScheme);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
