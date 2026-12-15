using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using PayLink.Api.Infrastructure.Persistence;
using PayLink.Api.Features.AccountsWallet.Interfaces;
using PayLink.Api.Features.AccountsWallet.Repositories;
using PayLink.Api.Features.AccountsWallet.Services;
using PayLink.Api.Features.Payments.Contracts;
using PayLink.Api.Features.Payments.Fraud;
using PayLink.Api.Features.Payments.Services;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// 1. Database Configuration

builder.Services.AddDbContext<PayLinkDbContext>(options =>
{
    options.UseNpgsql(
        builder.Configuration.GetConnectionString(
            "DefaultConnection"));
});

// 2. Controllers and JSON Configuration

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter());
    });

// 3. Swagger Configuration

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// 4. Repositories

builder.Services.AddScoped<
    IAccountRepository, AccountRepository>();

builder.Services.AddScoped<
    IWalletRepository, WalletRepository>();

// 5. Business Services

builder.Services.AddScoped<
    IAccountService, AccountService>();

builder.Services.AddScoped<
    IWalletService, WalletService>();

// Payment workflow (Person 2). Replace temporary fee/biller defaults during team integration.
builder.Services.Configure<PaymentFraudOptions>(builder.Configuration.GetSection("PayLink:Fraud"));
builder.Services.AddScoped<IFraudRule, AccountStatusRule>();
builder.Services.AddScoped<IFraudRule, SinglePaymentLimitRule>();
builder.Services.AddScoped<IFraudRule, DailyLimitRule>();
builder.Services.AddScoped<IFraudRule, VelocityRule>();
builder.Services.AddScoped<FraudCheckService>();
builder.Services.Configure<PaymentRetryOptions>(builder.Configuration.GetSection("PayLink:Payments"));
builder.Services.AddScoped<RefundService>();
builder.Services.AddScoped<PaymentOrchestrator>();
builder.Services.AddScoped<ReconciliationService>();
builder.Services.AddScoped<IFeeCalculator, UnconfiguredFeeCalculator>();
builder.Services.AddScoped<IBillerAdapterFactory, UnconfiguredBillerAdapterFactory>();
builder.Services.AddSingleton<IPaymentEventPublisher, LoggingPaymentEventPublisher>();
builder.Services.AddHostedService<UnknownPaymentRetryWorker>();

// 6. Authentication

builder.Services
    .AddAuthentication(
        BearerTokenDefaults.AuthenticationScheme)
    .AddBearerToken(options =>
    {
        options.BearerTokenExpiration =
            TimeSpan.FromMinutes(30);
    });

// 7. Authorization

builder.Services.AddAuthorization();

// 8. Login Rate Limiting

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode =
        StatusCodes.Status429TooManyRequests;

    options.AddFixedWindowLimiter(
        "local-login", limiter =>
    {
        limiter.PermitLimit = 10;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 0;
        limiter.AutoReplenishment = true;
    });
});

var app = builder.Build();

// 9. Local Admin Bootstrap

if (app.Configuration.GetValue<bool>(
    "PayLink:BootstrapLocalAdmin"))
{
    await LocalAdminBootstrap.RunAsync(app);
    return;
}

// 10. HTTPS Redirection

app.UseHttpsRedirection();

// 11. Local Development Swagger

if (app.Environment.IsDevelopment() &&
    app.Configuration.GetValue<bool>(
        "PayLink:EnableLocalDemo"))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// 12. Middleware Pipeline

app.UseRouting();

app.UseRateLimiter();

app.UseAuthentication();

app.UseAuthorization();

// 13. Home Endpoint

app.MapGet("/", () => "PayLink API is running");

// 14. Health Endpoint

app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy"
}));

// 15. Map Controllers

app.MapControllers();

// 16. Run Application

app.Run();