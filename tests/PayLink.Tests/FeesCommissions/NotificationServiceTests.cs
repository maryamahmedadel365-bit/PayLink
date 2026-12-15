using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using PayLink.Api.Features.AccountsWallet.DTOs;
using PayLink.Api.Features.AccountsWallet.Enums;
using PayLink.Api.Features.AccountsWallet.Interfaces;
using PayLink.Api.Features.AccountsWallet.Models;
using PayLink.Api.Features.Notifications.Interfaces;
using PayLink.Api.Features.Notifications.Models;
using PayLink.Api.Features.Notifications.Services;
using PayLink.Api.Infrastructure.Persistence;
using PayLink.Api.Infrastructure.Messaging;
using PayLink.Api.Infrastructure.Messaging.Events;
using PayLink.Api.Features.Notifications.Handlers;

namespace PayLink.Tests.FeesCommissions;

public sealed class NotificationServiceTests
{
    [Fact]
    public async Task Retries_three_times_then_marks_delivery_undelivered()
    {
        var sender = new FailingChannel(NotificationChannel.Sms);
        var service = new NotificationService(
            new[] { sender },
            NullLogger<NotificationService>.Instance);

        var result = await service.DeliverAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            NotificationChannel.Sms,
            "01000000000",
            "payment completed");

        Assert.Equal(NotificationStatus.Undelivered, result.Status);
        Assert.Equal(3, result.Attempts);
        Assert.Equal(3, sender.Attempts);
    }

    [Fact]
    public async Task Returns_sent_after_a_transient_failure()
    {
        var sender = new FailingChannel(NotificationChannel.Sms, failures: 1);
        var service = new NotificationService(
            new[] { sender },
            NullLogger<NotificationService>.Instance);

        var result = await service.DeliverAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            NotificationChannel.Sms,
            "01000000000",
            "payment completed");

        Assert.Equal(NotificationStatus.Sent, result.Status);
        Assert.Equal(2, result.Attempts);
    }

    [Fact]
    public async Task Persists_the_final_delivery_state_and_attempt_count()
    {
        var options = new DbContextOptionsBuilder<PayLinkDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new PayLinkDbContext(options);
        var sender = new FailingChannel(NotificationChannel.Sms, failures: 1);
        var service = new NotificationService(
            new[] { sender },
            NullLogger<NotificationService>.Instance,
            db);
        var paymentId = Guid.NewGuid();
        var accountId = Guid.NewGuid();

        var result = await service.DeliverAsync(
            paymentId,
            accountId,
            NotificationChannel.Sms,
            "01000000000",
            "payment completed");

        var persisted = await db.Notifications.SingleAsync();
        Assert.Equal(NotificationStatus.Sent, persisted.Status);
        Assert.Equal(2, persisted.Attempts);
        Assert.Equal(NotificationStatus.Sent, result.Status);
        Assert.Equal(paymentId, persisted.PaymentId);
        Assert.Equal(accountId, persisted.AccountId);
    }

    [Fact]
    public async Task Payment_completion_survives_sms_outage_and_persists_undelivered_status()
    {
        var databaseName = Guid.NewGuid().ToString();
        var options = new DbContextOptionsBuilder<PayLinkDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;
        var customerId = Guid.NewGuid();
        var paymentId = Guid.NewGuid();
        var sms = new FailingChannel(NotificationChannel.Sms);
        var email = new RecordingChannel(NotificationChannel.Email);
        var push = new RecordingChannel(NotificationChannel.Push);
        var account = new AccountResponse(
            customerId,
            "Sara",
            "sara@example.com",
            "01000000000",
            "Customer",
            Guid.NewGuid(),
            VerificationLevel.Basic,
            AccountStatus.Active,
            null);

        var services = new ServiceCollection()
            .AddLogging()
            .AddDbContext<PayLinkDbContext>(builder => builder.UseInMemoryDatabase(databaseName))
            .AddSingleton<INotificationChannel>(sms)
            .AddSingleton<INotificationChannel>(email)
            .AddSingleton<INotificationChannel>(push)
            .AddSingleton<IAccountService>(new StubAccountService(account))
            .AddScoped<NotificationService>()
            .AddSingleton<MessageTemplateRenderer>()
            .AddScoped<IEventHandler<PaymentCompletedEvent>, PaymentCompletedNotificationHandler>()
            .BuildServiceProvider();
        var bus = new InProcessEventBus(
            services.GetRequiredService<IServiceScopeFactory>());
        var payment = new PaymentCompletedEvent(
            EventId: Guid.NewGuid(),
            PaymentId: paymentId,
            PaymentReference: "PL-OUTAGE-1",
            CustomerId: customerId,
            AgentId: null,
            AgentWalletId: null,
            ServiceFee: 2.50m,
            Currency: "EGP",
            OccurredAt: DateTimeOffset.UtcNow,
            Version: 1);

        await bus.PublishAsync(payment);
        await bus.PublishAsync(payment);

        await using var verificationDb = new PayLinkDbContext(options);
        var notifications = await verificationDb.Notifications.ToListAsync();
        var smsNotification = notifications
            .Single(notification => notification.Channel == NotificationChannel.Sms);
        Assert.Equal(NotificationStatus.Undelivered, smsNotification.Status);
        Assert.Equal(3, smsNotification.Attempts);
        Assert.Equal(3, sms.Attempts);
        Assert.Equal(3, notifications.Count);
        Assert.Single(email.DeliveredBodies);
        Assert.Single(push.DeliveredBodies);
    }

    private sealed class FailingChannel : INotificationChannel
    {
        private int _remainingFailures;

        public FailingChannel(NotificationChannel channel, int failures = int.MaxValue)
        {
            Channel = channel;
            _remainingFailures = failures;
        }

        public NotificationChannel Channel { get; }
        public int Attempts { get; private set; }

        public Task SendAsync(
            string recipient,
            string body,
            CancellationToken cancellationToken = default)
        {
            Attempts++;
            if (_remainingFailures > 0)
            {
                _remainingFailures--;
                throw new InvalidOperationException("provider unavailable");
            }

            return Task.CompletedTask;
        }
    }

    private sealed class RecordingChannel : INotificationChannel
    {
        public RecordingChannel(NotificationChannel channel)
        {
            Channel = channel;
        }

        public NotificationChannel Channel { get; }
        public List<string> DeliveredBodies { get; } = [];

        public Task SendAsync(
            string recipient,
            string body,
            CancellationToken cancellationToken = default)
        {
            DeliveredBodies.Add(body);
            return Task.CompletedTask;
        }
    }

    private sealed class StubAccountService : IAccountService
    {
        private readonly AccountResponse _account;

        public StubAccountService(AccountResponse account)
        {
            _account = account;
        }

        public Task<AccountResponse?> GetAccountAsync(Guid accountId) =>
            Task.FromResult<AccountResponse?>(
                accountId == _account.Id ? _account : null);

        public Task<AccountResponse> RegisterAsync(RegisterRequest request) =>
            throw new NotSupportedException();

        public Task<AccountResponse> RegisterAgentAsync(
            RegisterAgentRequest request,
            Guid actorId) => throw new NotSupportedException();

        public Task<AccountResponse> VerifyAsync(Guid customerId, Guid actorId) =>
            throw new NotSupportedException();

        public Task<AccountResponse> BlockAsync(
            Guid customerId,
            Guid actorId,
            BlockAccountRequest request) => throw new NotSupportedException();

        public Task<AccountResponse> UnblockAsync(Guid customerId, Guid actorId) =>
            throw new NotSupportedException();

        public Task<Account?> AuthenticateAsync(LoginRequest request) =>
            throw new NotSupportedException();
    }
}
