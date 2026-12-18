namespace PayLink.Api.Features.Payments.DTOs;

public sealed record PaymentRequest(Guid CustomerId, Guid? AgentId, Guid ServiceId,
    string BillerCode, string BillerAccountRef, decimal Amount, string IdempotencyKey,
    Guid? InquiryId = null);
