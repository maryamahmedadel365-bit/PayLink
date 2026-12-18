using Microsoft.AspNetCore.Diagnostics;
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
using PayLink.Api.Features.FeesCommissions.Interfaces;
using PayLink.Api.Features.FeesCommissions.Handlers;
using PayLink.Api.Features.FeesCommissions.Models;
using PayLink.Api.Features.FeesCommissions.Repositories;
using PayLink.Api.Features.FeesCommissions.Services;
using PayLink.Api.Features.FeesCommissions.Strategies;
using PayLink.Api.Infrastructure.Messaging;
using PayLink.Api.Infrastructure.Messaging.Events;
using PayLink.Api.Infrastructure.Web;
using PayLink.Api.Features.Notifications.Handlers;
using PayLink.Api.Features.Notifications.Interfaces;
using PayLink.Api.Features.Notifications.Models;
using PayLink.Api.Features.Notifications.Services;
using PayLink.Api.Features.BillerCatalog.Contracts;
using PayLink.Api.Features.BillerCatalog.Services;
using PayLink.Api.Features.Reconciliation.Contracts;
using PayLink.Api.Features.Reconciliation.Services;
using PayLink.Api.Integrations;
using PayLink.Api.Integrations.Billers;
using PayLink.Api.Integrations.Billers.ElectroCo;
using PayLink.Api.Integrations.Billers.AquaCo;
using PayLink.Api.Integrations.Billers.TopUpNet;
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMemoryCache();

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

builder.Services.AddProblemDetails();

// 3. Swagger Configuration

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// 4. Repositories

builder.Services.AddScoped<
    IAccountRepository, AccountRepository>();

builder.Services.AddScoped<
    IWalletRepository, WalletRepository>();

// 5. Business Services

// Member 3 - Biller Catalog
builder.Services.AddScoped<BillerCatalogService>();
builder.Services.AddScoped<IBillerCatalog>(
    sp => sp.GetRequiredService<BillerCatalogService>());

// Member 3 - Settlement Ingestion
builder.Services.AddScoped<SettlementCsvParser>();
builder.Services.AddScoped<SettlementIngestionService>();

builder.Services.AddScoped<ISettlementRecordProvider>(
    sp => sp.GetRequiredService<SettlementIngestionService>());

// Member 3 - TopUpNet Callback
// Real biller adapters are registered as typed HTTP clients.
builder.Services.Configure<BillerAdapterOptions>(
    builder.Configuration.GetSection("PayLink:Billers"));
builder.Services.AddSingleton<ElectroCoV2Mapper>();
builder.Services.AddHttpClient<ElectroCoAdapter>((sp, client) =>
{
    var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<BillerAdapterOptions>>().Value;
    client.BaseAddress = new Uri(options.ElectroCoBaseUrl, UriKind.Absolute);
});
builder.Services.AddHttpClient<AquaCoAdapter>((sp, client) =>
{
    var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<BillerAdapterOptions>>().Value;
    client.BaseAddress = new Uri(options.AquaCoBaseUrl, UriKind.Absolute);
});
builder.Services.AddHttpClient<TopUpNetAdapter>((sp, client) =>
{
    var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<BillerAdapterOptions>>().Value;
    client.BaseAddress = new Uri(options.TopUpNetBaseUrl, UriKind.Absolute);
});
builder.Services.AddScoped<IBillerAdapterFactory, BillerAdapterFactory>();
builder.Services.AddScoped<ITopUpNetCallbackSink, PaymentOrchestratorTopUpNetCallbackSink>();

builder.Services.AddScoped<
    IAccountService, AccountService>();

builder.Services.AddScoped<
    IWalletService, WalletService>();
builder.Services.AddSingleton<ICardAuthorizationService, SimulatedCardAuthorizationService>();

// Payment workflow and fraud controls.
builder.Services.Configure<PaymentFraudOptions>(builder.Configuration.GetSection("PayLink:Fraud"));
builder.Services.AddScoped<IFraudRule, AccountStatusRule>();
builder.Services.AddScoped<IFraudRule, SinglePaymentLimitRule>();
builder.Services.AddScoped<IFraudRule, DailyLimitRule>();
builder.Services.AddScoped<IFraudRule, VelocityRule>();
builder.Services.AddScoped<FraudCheckService>();
builder.Services.Configure<PaymentRetryOptions>(builder.Configuration.GetSection("PayLink:Payments"));
builder.Services.Configure<PaymentDispatchOptions>(
    builder.Configuration.GetSection(PaymentDispatchOptions.SectionName));
builder.Services.AddScoped<RefundService>();
builder.Services.AddScoped<PaymentRefundRequestService>();
builder.Services.AddScoped<PaymentOrchestrator>();
builder.Services.AddScoped<BillInquiryService>();
builder.Services.AddScoped<PayLink.Api.Features.Reporting.Services.DailyAggregateReportService>();
builder.Services.AddScoped<ReconciliationService>();
builder.Services.AddScoped<
    PayLink.Api.Features.Payments.Contracts.IFeeCalculator,
    PaymentFeeCalculatorAdapter>();

builder.Services.AddSingleton<IPaymentEventPublisher, LoggingPaymentEventPublisher>();
builder.Services.AddHostedService<UnknownPaymentRetryWorker>();
builder.Services.AddHostedService<PaymentDispatchWorker>();
builder.Services.AddHostedService<PayLink.Api.Infrastructure.Messaging.Outbox.PaymentEventOutboxWorker>();
// Fees and commissions

var feeRules = builder.Configuration
    .GetSection(FeeRulesOptions.SectionName)
    .Get<FeeRulesOptions>() ?? new FeeRulesOptions();

feeRules.Validate();

var commissionActor = builder.Configuration
    .GetSection(CommissionActorOptions.SectionName)
    .Get<CommissionActorOptions>() ?? new CommissionActorOptions();

commissionActor.Validate();

builder.Services.AddSingleton(feeRules);
builder.Services.AddSingleton(commissionActor);
builder.Services.AddScoped<RuntimeSettingsService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IEventBus, InProcessEventBus>();
builder.Services.AddScoped<
    PayLink.Api.Features.FeesCommissions.Interfaces.IFeeCalculator,
    FeeCalculator>();
builder.Services.AddScoped<ICommissionService, CommissionService>();
builder.Services.AddScoped<ICommissionRepository, CommissionRepository>();
builder.Services.AddScoped<
    IEventHandler<PaymentCompletedEvent>,
    PaymentCompletedCommissionHandler>();
builder.Services.AddScoped<
    IEventHandler<PaymentCompletedEvent>,
    PaymentCompletedNotificationHandler>();
builder.Services.AddScoped<
    IEventHandler<PaymentRefundedEvent>,
    PaymentRefundedNotificationHandler>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddHostedService<NotificationRetryWorker>();
builder.Services.AddSingleton<MessageTemplateRenderer>();
builder.Services.AddSingleton<INotificationChannel>(serviceProvider =>
    new LoggingNotificationChannel(
        NotificationChannel.Sms,
        serviceProvider.GetRequiredService<ILogger<LoggingNotificationChannel>>()));
builder.Services.AddSingleton<INotificationChannel>(serviceProvider =>
    new LoggingNotificationChannel(
        NotificationChannel.Email,
        serviceProvider.GetRequiredService<ILogger<LoggingNotificationChannel>>()));
builder.Services.AddSingleton<INotificationChannel>(serviceProvider =>
    new LoggingNotificationChannel(
        NotificationChannel.Push,
        serviceProvider.GetRequiredService<ILogger<LoggingNotificationChannel>>()));
builder.Services.AddScoped<IFeeStrategy, FixedFeeStrategy>();
builder.Services.AddScoped<IFeeStrategy, PercentageFeeStrategy>();
builder.Services.AddScoped<IFeeStrategy, TieredFeeStrategy>();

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
    var loginPermitLimit = builder.Configuration.GetValue(
        "PayLink:RateLimiting:LoginPermitLimit", 10);

    options.AddFixedWindowLimiter(
        "local-login", limiter =>
    {
        limiter.PermitLimit = loginPermitLimit;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 0;
        limiter.AutoReplenishment = true;
    });
});

var app = builder.Build();

if (app.Configuration.GetValue<bool>("PayLink:ApplyMigrations"))
{
    await using var migrationScope = app.Services.CreateAsyncScope();
    var db = migrationScope.ServiceProvider
        .GetRequiredService<PayLinkDbContext>();
    await db.Database.MigrateAsync();
}

await CommissionActorBootstrap.RunAsync(
    app.Services,
    commissionActor);

if (app.Environment.IsDevelopment())
{
    await BillerCatalogBootstrap.RunAsync(app.Services);
}

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var exception = context.Features
            .Get<IExceptionHandlerFeature>()?.Error
            ?? new InvalidOperationException("Unknown request failure.");
        var statusCode = ApiExceptionMapping
            .GetStatusCode(exception);

        await Results.Problem(
            statusCode: statusCode,
            title: "The request could not be completed.",
            detail: ApiExceptionMapping.GetDetail(
                exception,
                statusCode))
            .ExecuteAsync(context);
    });
});

// 9. Local Admin Bootstrap

if (app.Configuration.GetValue<bool>(
    "PayLink:BootstrapLocalAdmin"))
{
    await LocalAdminBootstrap.RunAsync(app);
    return;
}

// Local Compose runs on HTTP; production deployments should terminate TLS at the ingress/proxy.
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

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

public partial class Program;
