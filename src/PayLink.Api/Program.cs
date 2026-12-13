using Microsoft.EntityFrameworkCore;
using PayLink.Api.Infrastructure.Persistence;
using PayLink.Api.Features.AccountsWallet.Interfaces;
using PayLink.Api.Features.AccountsWallet.Repositories;
using PayLink.Api.Features.AccountsWallet.Services;


var builder = WebApplication.CreateBuilder(args);

// Database connection
builder.Services.AddDbContext<PayLinkDbContext>(options =>
{
    options.UseNpgsql(
        builder.Configuration.GetConnectionString(
            "DefaultConnection"));
});

// Enable API Controllers
builder.Services.AddControllers();
builder.Services.AddScoped<IAccountRepository, AccountRepository>();

builder.Services.AddScoped<IWalletRepository, WalletRepository>();
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<IWalletService, WalletService>();

var app = builder.Build();

app.MapGet("/", () => "PayLink API is running");

app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy"
}));

app.MapControllers();

app.Run();