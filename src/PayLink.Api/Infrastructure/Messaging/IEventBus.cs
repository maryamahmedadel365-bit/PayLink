namespace PayLink.Api.Infrastructure.Messaging;

public interface IEventBus
{
    Task PublishAsync<TEvent>(
        TEvent eventMessage,
        CancellationToken cancellationToken = default);
}
