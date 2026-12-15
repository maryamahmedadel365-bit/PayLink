using Microsoft.Extensions.DependencyInjection;

namespace PayLink.Api.Infrastructure.Messaging;

public sealed class InProcessEventBus : IEventBus
{
    private readonly IServiceScopeFactory _scopeFactory;

    public InProcessEventBus(IServiceScopeFactory scopeFactory)
    {
        ArgumentNullException.ThrowIfNull(scopeFactory);
        _scopeFactory = scopeFactory;
    }

    public async Task PublishAsync<TEvent>(
        TEvent eventMessage,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(eventMessage);

        await using var scope = _scopeFactory.CreateAsyncScope();
        var handlers = scope.ServiceProvider
            .GetServices<IEventHandler<TEvent>>();

        foreach (var handler in handlers)
        {
            await handler.HandleAsync(
                eventMessage,
                cancellationToken);
        }
    }
}
