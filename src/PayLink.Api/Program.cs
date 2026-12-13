using Microsoft.EntityFrameworkCore;
using PayLink.Api.Infrastructure.Persistence;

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

var app = builder.Build();

app.MapGet("/", () => "PayLink API is running");

app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy"
}));

app.MapControllers();

app.Run();