using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using PayLink.Api.Features.Notifications.Interfaces;
using PayLink.Api.Features.Notifications.Models;
using PayLink.Api.Features.Notifications.Services;
using PayLink.Api.Infrastructure.Persistence;

namespace PayLink.Tests.FeesCommissions;

public sealed class NotificationRetryTests
{
    [Fact]
    public async Task PersistedUndeliveredNotification_IsRetriedAndMarkedSent()
    {
        var options = new DbContextOptionsBuilder<PayLinkDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new PayLinkDbContext(options);
        var channel = new RecoveringChannel();
        var service = new NotificationService([channel],
            NullLogger<NotificationService>.Instance, db);
        var result = await service.DeliverAsync(Guid.NewGuid(), Guid.NewGuid(),
            NotificationChannel.Sms, "01000000000", "payment completed");
        Assert.Equal(NotificationStatus.Undelivered, result.Status);
        var notification = await db.Notifications.SingleAsync();
        notification.ScheduleRetry(DateTime.UtcNow.AddSeconds(-1));
        await db.SaveChangesAsync();

        var retried = await service.RetryPersistedAsync(notification.Id, default);

        Assert.True(retried);
        Assert.Equal(NotificationStatus.Sent, notification.Status);
        Assert.Equal(4, notification.Attempts);
    }

    private sealed class RecoveringChannel : INotificationChannel
    {
        public NotificationChannel Channel => NotificationChannel.Sms;
        private int _attempts;
        public Task SendAsync(string recipient, string body, CancellationToken cancellationToken = default)
        {
            _attempts++;
            if (_attempts <= 3) throw new InvalidOperationException("provider unavailable");
            return Task.CompletedTask;
        }
    }
}
