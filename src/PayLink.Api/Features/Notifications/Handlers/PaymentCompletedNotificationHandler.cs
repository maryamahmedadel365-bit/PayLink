using PayLink.Api.Features.AccountsWallet.Interfaces;
using PayLink.Api.Features.Notifications.Models;
using PayLink.Api.Features.Notifications.Services;
using PayLink.Api.Infrastructure.Messaging;
using PayLink.Api.Infrastructure.Messaging.Events;

namespace PayLink.Api.Features.Notifications.Handlers;

public sealed class PaymentCompletedNotificationHandler
    : IEventHandler<PaymentCompletedEvent>
{
    private readonly IAccountService _accounts;
    private readonly NotificationService _notifications;
    private readonly MessageTemplateRenderer _templates;
    private readonly ILogger<PaymentCompletedNotificationHandler> _logger;

    public PaymentCompletedNotificationHandler(
        IAccountService accounts,
        NotificationService notifications,
        MessageTemplateRenderer templates,
        ILogger<PaymentCompletedNotificationHandler> logger)
    {
        _accounts = accounts;
        _notifications = notifications;
        _templates = templates;
        _logger = logger;
    }

    public async Task HandleAsync(
        PaymentCompletedEvent eventMessage,
        CancellationToken cancellationToken = default)
    {
        var account = await _accounts.GetAccountAsync(
            eventMessage.CustomerId);
        if (account == null)
        {
            _logger.LogWarning(
                "Payment {PaymentId} notification skipped because customer {CustomerId} was not found.",
                eventMessage.PaymentId, eventMessage.CustomerId);
            return;
        }

        var body = _templates.RenderPaymentCompleted(
            eventMessage.PaymentReference);
        await DeliverSafelyAsync(
            eventMessage, NotificationChannel.Sms, account.Phone, body, cancellationToken);
        await DeliverSafelyAsync(
            eventMessage, NotificationChannel.Email, account.Email, body, cancellationToken);
        await DeliverSafelyAsync(
            eventMessage, NotificationChannel.Push, account.Id.ToString(), body, cancellationToken);
    }

    private async Task DeliverSafelyAsync(
        PaymentCompletedEvent payment,
        NotificationChannel channel,
        string recipient,
        string body,
        CancellationToken cancellationToken)
    {
        try
        {
            await _notifications.DeliverAsync(
                payment.PaymentId,
                payment.CustomerId,
                channel,
                recipient,
                body,
                cancellationToken,
                payment.EventId);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(
                ex,
                "Notification delivery failed without affecting payment {PaymentId}.",
                payment.PaymentId);
        }
    }
}
