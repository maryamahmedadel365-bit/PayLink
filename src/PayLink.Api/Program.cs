using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using PayLink.Api.Infrastructure.Persistence;
using PayLink.Api.Features.AccountsWallet.Interfaces;
using PayLink.Api.Features.AccountsWallet.Repositories;
using PayLink.Api.Features.AccountsWallet.Services;
using Microsoft.AspNetCore.Authentication.BearerToken;

var builder = WebApplication.CreateBuilder(args);

// 1. Database configuration

builder.Services.AddDbContext<PayLinkDbContext>(options =>
{
    options.UseNpgsql(
        builder.Configuration.GetConnectionString(
            "DefaultConnection"));
});

// 2. Controllers and JSON configuration

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter());
    });

// 3. Swagger

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// 4. Repositories

builder.Services.AddScoped<
    IAccountRepository, AccountRepository>();

builder.Services.AddScoped<
    IWalletRepository, WalletRepository>();

// 5. Services

builder.Services.AddScoped<
    IAccountService, AccountService>();

builder.Services.AddScoped<
    IWalletService, WalletService>();
builder.Services
    .AddAuthentication(
        BearerTokenDefaults.AuthenticationScheme)
    .AddBearerToken(options =>
    {
        options.BearerTokenExpiration =
            TimeSpan.FromMinutes(30);
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// 6. Local development Swagger

if (app.Environment.IsDevelopment() &&
    app.Configuration.GetValue<bool>(
        "PayLink:EnableLocalDemo"))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// 7. Home endpoint

app.MapGet("/", () => "PayLink API is running");

// 8. Health endpoint

app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy"
}));

// 9. Map controllers
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();