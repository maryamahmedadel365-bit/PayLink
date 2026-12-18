using Microsoft.EntityFrameworkCore;
using PayLink.Api.Features.BillerCatalog.Models;
using PayLink.Api.Features.Payments.Contracts;
using PayLink.Api.Features.Payments.DTOs;
using PayLink.Api.Features.Payments.Enums;
using PayLink.Api.Features.Payments.Models;
using PayLink.Api.Infrastructure.Persistence;

namespace PayLink.Api.Features.Payments.Services;

public sealed class BillInquiryService(PayLinkDbContext db, IBillerAdapterFactory billers,
    IFeeCalculator fees)
{
    private static readonly TimeSpan InquiryLifetime = TimeSpan.FromMinutes(5);

    public async Task<BillInquiryResponse> InquireAsync(BillInquiryRequest request,
        Guid actorId, CancellationToken ct)
    {
        if (request.CustomerId == Guid.Empty || request.ServiceId == Guid.Empty ||
            string.IsNullOrWhiteSpace(request.BillerCode) ||
            string.IsNullOrWhiteSpace(request.BillerAccountRef))
            throw new ArgumentException("Customer, service, biller and account reference are required.");

        var customer = await db.Customers.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == request.CustomerId, ct)
            ?? throw new KeyNotFoundException("Customer account not found.");
        if (actorId != customer.Id)
            throw new UnauthorizedAccessException("Only the customer can request this inquiry.");

        var service = await db.BillerServices.AsNoTracking()
            .Include(x => x.Biller)
            .SingleOrDefaultAsync(x => x.Id == request.ServiceId && x.IsEnabled, ct)
            ?? throw new KeyNotFoundException("Enabled biller service not found.");
        if (service.Biller is null || !service.Biller.IsEnabled ||
            !string.Equals(service.Biller.Code, request.BillerCode.Trim(), StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("The selected service does not belong to the requested biller.");

        var result = await billers.GetAdapter(service.Biller.Code)
            .InquireAsync(new BillerInquiryCommand(request.BillerAccountRef.Trim(), "EGP"), ct);
        if (result.Status != BillerResultStatus.Confirmed || result.Amount is null || result.Amount <= 0m)
            throw new InvalidOperationException(result.Message ?? result.ErrorCode ?? "The biller could not produce an inquiry.");

        var fee = await fees.CalculateAsync(service.Id, service.Biller.Code, result.Amount.Value,
            DateTime.UtcNow, ct);
        var now = DateTime.UtcNow;
        var inquiry = new BillInquiry(request.CustomerId, service.Id, service.Biller.Code,
            request.BillerAccountRef, result.Amount.Value, fee, "EGP", now,
            now.Add(InquiryLifetime), result.BillerReference);
        db.BillInquiries.Add(inquiry);
        await db.SaveChangesAsync(ct);

        return ToResponse(inquiry);
    }

    public async Task<BillInquiry?> GetValidAsync(Guid id, Guid customerId, CancellationToken ct)
    {
        var inquiry = await db.BillInquiries.SingleOrDefaultAsync(x => x.Id == id, ct);
        return inquiry is not null && inquiry.CustomerId == customerId &&
            inquiry.ExpiresAtUtc > DateTime.UtcNow ? inquiry : null;
    }

    public static BillInquiryResponse ToResponse(BillInquiry inquiry) => new(inquiry.Id,
        inquiry.CustomerId, inquiry.ServiceId, inquiry.BillerCode, inquiry.AccountReference,
        inquiry.Amount, inquiry.Fee, inquiry.Total, inquiry.Currency,
        inquiry.ExpiresAtUtc, inquiry.BillerReference);
}
