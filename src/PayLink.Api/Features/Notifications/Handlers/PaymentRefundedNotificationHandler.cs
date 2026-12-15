using PayLink.Api.Features.AccountsWallet.Interfaces;
using PayLink.Api.Features.Notifications.Models;
using PayLink.Api.Features.Notifications.Services;
using PayLink.Api.Infrastructure.Messaging;
using PayLink.Api.Infrastructure.Messaging.Events;

namespace PayLink.Api.Features.Notifications.Handlers;

public sealed class PaymentRefundedNotificationHandler
    : IEventHandler<PaymentRefundedEvent>
{
    private readonly IAccountService _accounts;
    private readonly NotificationService _notifications;
    private readonly MessageTemplateRenderer _templates;
    private readonly ILogger<PaymentRefundedNotificationHandler> _logger;

    public PaymentRefundedNotificationHandler(
        IAccountService accounts,
        NotificationService notifications,
        MessageTemplateRenderer templates,
        ILogger<PaymentRefundedNotificationHandler> logger)
    {
        _accounts = accounts;
        _notifications = notifications;
        _templates = templates;
        _logger = logger;
    }

    public async Task HandleAsync(
        PaymentRefundedEvent eventMessage,
        CancellationToken cancellationToken = default)
    {
        var account = await _accounts.GetAccountAsync(eventMessage.CustomerId);
        if (account == null)
        {
            _logger.LogWarning(
                "Refund notification skipped because customer {CustomerId} was not found.",
                eventMessage.CustomerId);
            return;
        }

        var body = _templates.RenderPaymentRefunded(
            eventMessage.PaymentReference,
            eventMessage.Reason);

        await DeliverSafelyAsync(
            eventMessage,
            NotificationChannel.Sms,
            account.Phone,
            body,
            cancellationToken);
    }

    private async Task DeliverSafelyAsync(
        PaymentRefundedEvent payment,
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
                "Refund notification failed without affecting payment {PaymentId}.",
                payment.PaymentId);
        }
    }
}
