using Microsoft.EntityFrameworkCore;
namespace PayLink.Api.Features.Payments.Services;

public sealed class UnknownPaymentRetryWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<UnknownPaymentRetryWorker> _logger;

    public UnknownPaymentRetryWorker(IServiceScopeFactory scopeFactory, IConfiguration configuration,
        ILogger<UnknownPaymentRetryWorker> logger)
    { _scopeFactory = scopeFactory; _configuration = configuration; _logger = logger; }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var configuredActor = _configuration["PayLink:Payments:UnknownRetryServiceActorId"];
        if (!Guid.TryParse(configuredActor, out var serviceActorId) || serviceActorId == Guid.Empty)
        {
            _logger.LogWarning("Unknown-payment retry worker is disabled: configure PayLink:Payments:UnknownRetryServiceActorId with an existing service account ID.");
            return;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                var orchestrator = scope.ServiceProvider.GetRequiredService<PaymentOrchestrator>();
                var processed = await orchestrator.RunDueUnknownQueriesAsync(serviceActorId, stoppingToken);
                if (processed > 0) _logger.LogInformation("Processed {Count} due Unknown payment queries.", processed);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unknown-payment retry batch failed.");
            }
        }
    }
}
