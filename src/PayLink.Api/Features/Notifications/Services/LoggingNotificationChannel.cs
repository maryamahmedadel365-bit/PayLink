using PayLink.Api.Features.Notifications.Interfaces;
using PayLink.Api.Features.Notifications.Models;

namespace PayLink.Api.Features.Notifications.Services;

public sealed class LoggingNotificationChannel : INotificationChannel
{
    private readonly ILogger<LoggingNotificationChannel> _logger;

    public LoggingNotificationChannel(
        NotificationChannel channel,
        ILogger<LoggingNotificationChannel> logger)
    {
        Channel = channel;
        _logger = logger;
    }

    public NotificationChannel Channel { get; }

    public Task SendAsync(
        string recipient,
        string body,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Notification sent through {Channel} to {Recipient}: {Body}",
            Channel, recipient, body);
        return Task.CompletedTask;
    }
}
