using PayLink.Api.Features.Payments.Enums;
namespace PayLink.Api.Features.Payments.DTOs;

public sealed record PaymentResponse(Guid Id, string Reference, PaymentStatus Status,
    decimal Amount, decimal Fee, decimal Total, string? FailureReason, DateTime CreatedAt);
