using Microsoft.EntityFrameworkCore;
using PayLink.Api.Features.Notifications.Interfaces;
using PayLink.Api.Features.Notifications.Models;
using PayLink.Api.Infrastructure.Persistence;

namespace PayLink.Api.Features.Notifications.Services;

public sealed class NotificationService
{
    private const int MaxAttempts = 3;
    private readonly IReadOnlyDictionary<NotificationChannel, INotificationChannel> _channels;
    private readonly ILogger<NotificationService> _logger;
    private readonly PayLinkDbContext? _db;

    public NotificationService(
        IEnumerable<INotificationChannel> channels,
        ILogger<NotificationService> logger,
        PayLinkDbContext? db = null)
    {
        ArgumentNullException.ThrowIfNull(channels);
        ArgumentNullException.ThrowIfNull(logger);

        _channels = channels.ToDictionary(channel => channel.Channel);
        _logger = logger;
        _db = db;
    }

    public async Task<NotificationDelivery> DeliverAsync(
        Guid paymentId,
        Guid recipientId,
        NotificationChannel channel,
        string recipient,
        string body,
        CancellationToken cancellationToken = default,
        Guid? eventId = null)
    {
        if (paymentId == Guid.Empty || recipientId == Guid.Empty)
        {
            throw new ArgumentException("Payment and recipient are required.");
        }

        if (string.IsNullOrWhiteSpace(recipient) || string.IsNullOrWhiteSpace(body))
        {
            throw new ArgumentException("Recipient and body are required.");
        }

        if (!_channels.TryGetValue(channel, out var sender))
        {
            throw new InvalidOperationException($"No sender is registered for {channel}.");
        }

        var notificationEventId = eventId ?? Guid.NewGuid();
        Notification? notification = null;
        if (_db != null)
        {
            notification = await _db.Notifications
                .SingleOrDefaultAsync(
                    item => item.EventId == notificationEventId && item.Channel == channel,
                    cancellationToken);

            if (notification != null && notification.Status != NotificationStatus.Pending)
            {
                return ToDelivery(notification);
            }
        }

        if (_db != null && notification == null)
        {
            notification = new Notification(
                notificationEventId,
                paymentId,
                recipientId,
                channel,
                recipient,
                body);
            _db!.Notifications.Add(notification);
            try
            {
                await _db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                _db.ChangeTracker.Clear();
                var existing = await _db.Notifications
                    .SingleOrDefaultAsync(
                        item => item.EventId == notificationEventId && item.Channel == channel,
                        cancellationToken);
                if (existing != null)
                {
                    return ToDelivery(existing);
                }

                throw;
            }
        }

        var attempts = notification?.Attempts ?? 0;
        while (attempts < MaxAttempts)
        {
            attempts++;
            notification?.RecordAttempt(DateTime.UtcNow);
            if (notification != null)
            {
                await _db!.SaveChangesAsync(cancellationToken);
            }

            try
            {
                await sender.SendAsync(recipient, body, cancellationToken);
                notification?.MarkSent(DateTime.UtcNow);
                if (notification != null)
                {
                    await _db!.SaveChangesAsync(cancellationToken);
                }

                return new NotificationDelivery(
                    Guid.NewGuid(), paymentId, recipientId, channel,
                    recipient, body, NotificationStatus.Sent, attempts);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(
                    ex,
                    "Notification attempt {Attempt} failed for payment {PaymentId} on {Channel}.",
                    attempts, paymentId, channel);
            }
        }

        notification?.MarkUndelivered();
        if (notification != null)
        {
            await _db!.SaveChangesAsync(cancellationToken);
        }

        return new NotificationDelivery(
            Guid.NewGuid(), paymentId, recipientId, channel,
            recipient, body, NotificationStatus.Undelivered, attempts);
    }

    public async Task<bool> RetryPersistedAsync(Guid notificationId, CancellationToken ct)
    {
        if (_db is null) return false;
        var notification = await _db.Notifications.SingleOrDefaultAsync(x => x.Id == notificationId, ct);
        if (notification is null || notification.Status != NotificationStatus.Undelivered ||
            notification.RetryAttempts >= 3 ||
            notification.NextAttemptAtUtc > DateTime.UtcNow ||
            !_channels.TryGetValue(notification.Channel, out var sender))
            return false;

        notification.RecordAttempt(DateTime.UtcNow);
        try
        {
            await sender.SendAsync(notification.Recipient, notification.Body, ct);
            notification.MarkRetrySent(DateTime.UtcNow);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            notification.ScheduleRetry(DateTime.UtcNow.AddSeconds(30 * (notification.RetryAttempts + 1)));
            _logger.LogWarning(ex, "Durable notification retry {RetryAttempt} failed for {NotificationId}.",
                notification.RetryAttempts, notification.Id);
        }
        await _db.SaveChangesAsync(ct);
        return notification.Status == NotificationStatus.Sent;
    }

    private static NotificationDelivery ToDelivery(Notification notification) =>
        new(
            notification.Id,
            notification.PaymentId,
            notification.AccountId,
            notification.Channel,
            notification.Recipient,
            notification.Body,
            notification.Status,
            notification.Attempts);
}
