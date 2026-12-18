namespace PayLink.Api.Features.Payments.DTOs;

public sealed record BillInquiryRequest(Guid CustomerId, Guid ServiceId,
    string BillerCode, string BillerAccountRef);
