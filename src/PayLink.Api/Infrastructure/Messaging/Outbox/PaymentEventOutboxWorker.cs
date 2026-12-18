using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PayLink.Api.Infrastructure.Messaging.Events;
using PayLink.Api.Infrastructure.Persistence;

namespace PayLink.Api.Infrastructure.Messaging.Outbox;

public sealed class PaymentEventOutboxWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<PaymentEventOutboxWorker> _logger;

    public PaymentEventOutboxWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<PaymentEventOutboxWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await DispatchDueEventsAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Payment event outbox scan failed.");
            }

            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        }
    }

    internal async Task DispatchDueEventsAsync(CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PayLinkDbContext>();
        var eventBus = scope.ServiceProvider.GetRequiredService<IEventBus>();
        var now = DateTime.UtcNow;

        var events = await db.PaymentEventOutboxes
            .Where(item =>
                ((item.Status == PaymentEventOutboxStatus.Pending ||
                  item.Status == PaymentEventOutboxStatus.Failed) &&
                 item.NextAttemptAtUtc <= now) ||
                (item.Status == PaymentEventOutboxStatus.Processing &&
                 item.ClaimedAtUtc < now.AddMinutes(-5)))
            .OrderBy(item => item.NextAttemptAtUtc)
            .Take(25)
            .ToListAsync(cancellationToken);

        foreach (var outbox in events)
        {
            outbox.MarkProcessing(now);
            await db.SaveChangesAsync(cancellationToken);

            try
            {
                await DispatchAsync(outbox, eventBus, cancellationToken);
                outbox.MarkProcessed(DateTime.UtcNow);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                outbox.MarkFailed(DateTime.UtcNow, exception.Message);
                _logger.LogError(exception, "Payment event {EventId} dispatch failed.", outbox.EventId);
            }

            await db.SaveChangesAsync(cancellationToken);
        }
    }

    private static Task DispatchAsync(
        PaymentEventOutbox outbox,
        IEventBus eventBus,
        CancellationToken cancellationToken) => outbox.EventType switch
        {
            nameof(PaymentCompletedEvent) => eventBus.PublishAsync(
                JsonSerializer.Deserialize<PaymentCompletedEvent>(outbox.Payload)
                    ?? throw new InvalidOperationException("Invalid completed-payment event payload."),
                cancellationToken),
            nameof(PaymentRefundedEvent) => eventBus.PublishAsync(
                JsonSerializer.Deserialize<PaymentRefundedEvent>(outbox.Payload)
                    ?? throw new InvalidOperationException("Invalid refunded-payment event payload."),
                cancellationToken),
            _ => throw new InvalidOperationException($"Unsupported payment event type '{outbox.EventType}'.")
        };
}
