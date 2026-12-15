namespace PayLink.Api.Infrastructure.Messaging;

public interface IEventHandler<in TEvent>
{
    Task HandleAsync(
        TEvent eventMessage,
        CancellationToken cancellationToken = default);
}
