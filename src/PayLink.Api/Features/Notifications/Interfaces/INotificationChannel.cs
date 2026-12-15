using PayLink.Api.Features.Notifications.Models;

namespace PayLink.Api.Features.Notifications.Interfaces;

public interface INotificationChannel
{
    NotificationChannel Channel { get; }

    Task SendAsync(
        string recipient,
        string body,
        CancellationToken cancellationToken = default);
}
