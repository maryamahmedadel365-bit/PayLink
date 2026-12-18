namespace PayLink.Api.Features.Payments.DTOs;

public sealed record CreateRefundRequest(decimal Amount, string Reason);
public sealed record RefundRequestResponse(Guid Id, Guid PaymentId, Guid CustomerId,
    decimal Amount, string Reason, string Status, DateTime RequestedAtUtc,
    DateTime? DecidedAtUtc, Guid? DecidedBy);
