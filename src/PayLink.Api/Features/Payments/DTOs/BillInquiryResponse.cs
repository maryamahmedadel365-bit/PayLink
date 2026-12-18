namespace PayLink.Api.Features.Payments.DTOs;

public sealed record BillInquiryResponse(Guid InquiryId, Guid CustomerId, Guid ServiceId,
    string BillerCode, string BillerAccountRef, decimal Amount, decimal Fee,
    decimal Total, string Currency, DateTime ExpiresAtUtc, string? BillerReference);
