using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PayLink.Api.Features.Payments.Enums;
using PayLink.Api.Features.Payments.Models;
using PayLink.Api.Infrastructure.Persistence;

namespace PayLink.Api.Features.Payments.Services;

public sealed class PaymentDispatchWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<PaymentDispatchWorker> _logger;
    private readonly PaymentDispatchOptions _options;

    public PaymentDispatchWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<PaymentDispatchOptions> options,
        ILogger<PaymentDispatchWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _options = options.Value;
        _options.Validate();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(
            TimeSpan.FromMilliseconds(_options.PollIntervalMilliseconds));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await ProcessBatchAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Payment dispatch batch failed.");
            }
        }
    }

    private async Task ProcessBatchAsync(CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PayLinkDbContext>();
        var now = DateTime.UtcNow;
        await db.PaymentDispatches
            .Where(dispatch => dispatch.Status == PaymentDispatchStatus.Processing &&
                dispatch.ClaimedAtUtc < now.AddMinutes(-5))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(dispatch => dispatch.Status, PaymentDispatchStatus.Pending)
                .SetProperty(dispatch => dispatch.ClaimedAtUtc, (DateTime?)null), cancellationToken);

        var candidates = await db.PaymentDispatches.AsNoTracking()
            .Where(dispatch => dispatch.Status == PaymentDispatchStatus.Pending &&
                dispatch.NextAttemptAtUtc <= now)
            .OrderBy(dispatch => dispatch.NextAttemptAtUtc)
            .Take(_options.BatchSize)
            .Select(dispatch => new DispatchWork(
                dispatch.Id, dispatch.PaymentId, dispatch.ActorId))
            .ToListAsync(cancellationToken);

        var pending = new List<DispatchWork>(candidates.Count);
        foreach (var candidate in candidates)
        {
            var claimed = await db.PaymentDispatches
                .Where(dispatch => dispatch.Id == candidate.DispatchId &&
                    dispatch.Status == PaymentDispatchStatus.Pending)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(dispatch => dispatch.Status, PaymentDispatchStatus.Processing)
                    .SetProperty(dispatch => dispatch.ClaimedAtUtc, now), cancellationToken);
            if (claimed == 1) pending.Add(candidate);
        }

        await Parallel.ForEachAsync(
            pending,
            new ParallelOptions
            {
                MaxDegreeOfParallelism = _options.MaxConcurrency,
                CancellationToken = cancellationToken
            },
            ProcessOneAsync);
    }

    private async ValueTask ProcessOneAsync(DispatchWork work, CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var services = scope.ServiceProvider;
            var orchestrator = services.GetRequiredService<PaymentOrchestrator>();
            await orchestrator.ProcessDispatchedAsync(work.PaymentId, work.ActorId, cancellationToken);

            var db = services.GetRequiredService<PayLinkDbContext>();
            var dispatch = await db.PaymentDispatches.SingleAsync(
                item => item.Id == work.DispatchId, cancellationToken);
            dispatch.MarkCompleted(DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            await ScheduleRetryAsync(work.DispatchId, ex, cancellationToken);
        }
    }

    private async Task ScheduleRetryAsync(Guid dispatchId, Exception exception,
        CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PayLinkDbContext>();
        var dispatch = await db.PaymentDispatches.SingleOrDefaultAsync(
            item => item.Id == dispatchId, cancellationToken);
        if (dispatch is null || dispatch.Status == PaymentDispatchStatus.Completed)
            return;

        var delaySeconds = Math.Min(60, Math.Pow(2, Math.Min(dispatch.Attempts, 5)));
        dispatch.ScheduleRetry(DateTime.UtcNow.AddSeconds(delaySeconds), exception.Message);
        await db.SaveChangesAsync(cancellationToken);
        _logger.LogWarning(exception, "Payment dispatch {DispatchId} will retry in {DelaySeconds} seconds.",
            dispatchId, delaySeconds);
    }

    private sealed record DispatchWork(Guid DispatchId, Guid PaymentId, Guid ActorId);
}
