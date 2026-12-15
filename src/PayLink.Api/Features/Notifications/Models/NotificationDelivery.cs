namespace PayLink.Api.Features.Notifications.Models;

public sealed record NotificationDelivery(
    Guid Id,
    Guid PaymentId,
    Guid RecipientId,
    NotificationChannel Channel,
    string Recipient,
    string Body,
    NotificationStatus Status,
    int Attempts);
