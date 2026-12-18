using Microsoft.EntityFrameworkCore;
using PayLink.Api.Features.Notifications.Models;
using PayLink.Api.Infrastructure.Persistence;

namespace PayLink.Api.Features.Notifications.Services;

public sealed class NotificationRetryWorker(IServiceScopeFactory scopes,
    ILogger<NotificationRetryWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await ProcessAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Notification retry batch failed.");
            }
        }
    }

    private async Task ProcessAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PayLinkDbContext>();
        var ids = await db.Notifications.AsNoTracking()
            .Where(x => x.Status == NotificationStatus.Undelivered &&
                x.RetryAttempts < 3 && x.NextAttemptAtUtc <= DateTime.UtcNow)
            .OrderBy(x => x.NextAttemptAtUtc)
            .Take(50)
            .Select(x => x.Id)
            .ToListAsync(ct);
        var service = scope.ServiceProvider.GetRequiredService<NotificationService>();
        foreach (var id in ids)
            await service.RetryPersistedAsync(id, ct);
    }
}
