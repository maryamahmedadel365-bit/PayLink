using Microsoft.EntityFrameworkCore;
using PayLink.Api.Features.AccountsWallet.Interfaces;
using PayLink.Api.Features.Payments.DTOs;
using PayLink.Api.Features.Payments.Enums;
using PayLink.Api.Features.Payments.Models;
using PayLink.Api.Infrastructure.Persistence;

namespace PayLink.Api.Features.Payments.Services;

public sealed class PaymentRefundRequestService(PayLinkDbContext db, IWalletService wallet)
{
    public async Task<RefundRequestResponse> CreateAsync(Guid paymentId, Guid actorId,
        CreateRefundRequest request, CancellationToken ct)
    {
        var payment = await db.Payments.SingleOrDefaultAsync(x => x.Id == paymentId, ct)
            ?? throw new KeyNotFoundException("Payment not found.");
        if (payment.CustomerId != actorId)
            throw new UnauthorizedAccessException("Only the payment customer can request a refund.");
        if (payment.Status != PaymentStatus.Completed)
            throw new InvalidOperationException("Only completed payments can be refunded by request.");
        if (request.Amount <= 0m || request.Amount > payment.Total)
            throw new ArgumentOutOfRangeException(nameof(request.Amount), "Refund amount must be within the completed payment total.");
        if (await db.PaymentRefundRequests.AnyAsync(x => x.PaymentId == paymentId &&
            x.Status != RefundRequestStatus.Rejected, ct))
            throw new InvalidOperationException("A refund request already exists for this payment.");

        var refund = new PaymentRefundRequest(paymentId, payment.CustomerId, request.Amount, request.Reason);
        db.PaymentRefundRequests.Add(refund);
        await db.SaveChangesAsync(ct);
        return ToResponse(refund);
    }

    public async Task<RefundRequestResponse> DecideAsync(Guid paymentId, Guid requestId, Guid actorId,
        bool approve, CancellationToken ct)
    {
        var refund = await db.PaymentRefundRequests.SingleOrDefaultAsync(x => x.Id == requestId, ct)
            ?? throw new KeyNotFoundException("Refund request not found.");
        if (refund.PaymentId != paymentId)
            throw new ArgumentException("Refund request does not belong to the payment route.");
        if (refund.Status != RefundRequestStatus.Pending)
            return ToResponse(refund);
        var payment = await db.Payments.SingleAsync(x => x.Id == refund.PaymentId, ct);
        if (approve)
        {
            await wallet.CreditRefundAsync(payment.WalletId, refund.Amount, refund.Id,
                payment.Id, actorId, ct);
            refund.Approve(actorId);
        }
        else
        {
            refund.Reject(actorId);
        }
        await db.SaveChangesAsync(ct);
        return ToResponse(refund);
    }

    public static RefundRequestResponse ToResponse(PaymentRefundRequest refund) => new(
        refund.Id, refund.PaymentId, refund.CustomerId, refund.Amount, refund.Reason,
        refund.Status.ToString(), refund.RequestedAtUtc, refund.DecidedAtUtc, refund.DecidedBy);
}
