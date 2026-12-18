using Microsoft.EntityFrameworkCore;
using PayLink.Api.Features.FeesCommissions.Models;
using PayLink.Api.Features.Payments.Enums;
using PayLink.Api.Features.Reporting.DTOs;
using PayLink.Api.Infrastructure.Persistence;

namespace PayLink.Api.Features.Reporting.Services;

public sealed class DailyAggregateReportService
{
    private static readonly PaymentStatus[] FailureStatuses =
    {
        PaymentStatus.Failed,
        PaymentStatus.Rejected,
        PaymentStatus.Refunded
    };

    private readonly PayLinkDbContext _db;

    public DailyAggregateReportService(PayLinkDbContext db) => _db = db;

    public async Task<DailyAggregateReport> GetAsync(
        DateTime startUtc,
        DateTime endUtc,
        CancellationToken cancellationToken = default)
    {
        ValidateRange(startUtc, endUtc);

        var payments = await _db.Payments
            .AsNoTracking()
            .Where(payment => payment.CreatedAt >= startUtc && payment.CreatedAt < endUtc)
            .Select(payment => new
            {
                payment.Id,
                payment.BillerCode,
                payment.Fee,
                payment.Status
            })
            .ToListAsync(cancellationToken);

        var commissions = await (
            from commission in _db.CommissionRecords.AsNoTracking()
            join payment in _db.Payments.AsNoTracking()
                on commission.PaymentId equals payment.Id
            where commission.Status == CommissionRecordStatus.Credited
                && commission.CreditedAtUtc >= startUtc
                && commission.CreditedAtUtc < endUtc
                && payment.CreatedAt >= startUtc
                && payment.CreatedAt < endUtc
            select new
            {
                payment.BillerCode,
                commission.CommissionAmount
            })
            .ToListAsync(cancellationToken);

        var paymentGroups = payments
            .GroupBy(payment => payment.BillerCode, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                group => group.Key,
                group => new
                {
                    PaymentCount = group.Count(),
                    FeesEarned = group
                        .Where(payment => payment.Status == PaymentStatus.Completed)
                        .Sum(payment => payment.Fee),
                    FailureCount = group.Count(payment => FailureStatuses.Contains(payment.Status))
                },
                StringComparer.OrdinalIgnoreCase);

        var commissionGroups = commissions
            .GroupBy(commission => commission.BillerCode, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                group => group.Key,
                group => group.Sum(commission => commission.CommissionAmount),
                StringComparer.OrdinalIgnoreCase);

        var billers = paymentGroups.Keys
            .Union(commissionGroups.Keys, StringComparer.OrdinalIgnoreCase)
            .OrderBy(code => code, StringComparer.OrdinalIgnoreCase)
            .Select(code =>
            {
                paymentGroups.TryGetValue(code, out var paymentGroup);
                commissionGroups.TryGetValue(code, out var commissionTotal);
                return new DailyBillerAggregate(
                    code,
                    paymentGroup?.PaymentCount ?? 0,
                    paymentGroup?.FeesEarned ?? 0m,
                    commissionTotal,
                    paymentGroup?.FailureCount ?? 0);
            })
            .ToArray();

        return new DailyAggregateReport(
            startUtc,
            endUtc,
            billers,
            payments.Count,
            billers.Sum(biller => biller.FeesEarned),
            billers.Sum(biller => biller.CommissionsPaid),
            billers.Sum(biller => biller.FailureCount));
    }

    private static void ValidateRange(DateTime startUtc, DateTime endUtc)
    {
        if (startUtc.Kind != DateTimeKind.Utc || endUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Report dates must be UTC.");

        if (startUtc >= endUtc)
            throw new ArgumentException("The report start must be before the report end.");

        if (endUtc - startUtc > TimeSpan.FromDays(31))
            throw new ArgumentException("The report range cannot exceed 31 days.");
    }
}
