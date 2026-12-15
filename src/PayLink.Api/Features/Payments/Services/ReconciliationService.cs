using Microsoft.EntityFrameworkCore;
using PayLink.Api.Features.Payments.DTOs;
using PayLink.Api.Features.Payments.Contracts;
using PayLink.Api.Features.Payments.Models;
using PayLink.Api.Features.Payments.Enums;
using PayLink.Api.Infrastructure.Persistence;
namespace PayLink.Api.Features.Payments.Services;

public sealed class ReconciliationService
{
    private readonly PayLinkDbContext _db;
    private readonly PaymentOrchestrator? _payments;
    public ReconciliationService(PayLinkDbContext db) : this(db, null) { }
    public ReconciliationService(PayLinkDbContext db, PaymentOrchestrator? payments)
    { _db = db; _payments = payments; }

    // Person 3 owns file parsing and normalization; this method accepts that stable normalized contract.
    public async Task<ReconciliationReport> ReconcileAsync(IEnumerable<SettlementRecordDto> normalizedRecords,
        Guid actorId, CancellationToken cancellationToken)
    {
        var records = normalizedRecords
            .GroupBy(r => $"{r.PaymentReference}|{r.BillerReference}", StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First()).ToList();
        if (records.Count == 0)
            throw new ArgumentException("A settlement batch must contain at least one normalized record.");
        var settlementDate = records[0].SettlementDate;
        if (records.Any(row => row.SettlementDate != settlementDate))
            throw new ArgumentException("One reconciliation run must contain records from a single settlement date.");

        foreach (var row in records)
        {
            if (string.IsNullOrWhiteSpace(row.PaymentReference) ||
                string.IsNullOrWhiteSpace(row.BillerReference) ||
                string.IsNullOrWhiteSpace(row.Status) || row.Amount < 0m ||
                row.Amount != decimal.Round(row.Amount, 2))
                throw new ArgumentException("Settlement records require a payment reference and a valid decimal amount.");
            var duplicate = await _db.SettlementRecords.AnyAsync(x =>
                x.PaymentReference == row.PaymentReference && x.BillerReference == row.BillerReference && x.SettlementDate == row.SettlementDate, cancellationToken);
            if (!duplicate)
                _db.SettlementRecords.Add(new SettlementRecord(row.PaymentReference, row.BillerReference, row.Amount, row.Status, row.SettlementDate));
        }
        await _db.SaveChangesAsync(cancellationToken);

        var differences = new List<(Guid? PaymentId, string Reference, string Type, string PayLink, string Biller)>();
        // A settlement file is a dated batch: compare only its records and PayLink payments
        // created on that same UTC date, not every historical payment/settlement row.
        var allPayments = await _db.Payments.ToListAsync(cancellationToken);
        var payments = allPayments.Where(p => DateOnly.FromDateTime(p.CreatedAt) == settlementDate).ToList();
        var byReference = records.GroupBy(x => x.PaymentReference, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.Last(), StringComparer.OrdinalIgnoreCase);

        foreach (var payment in payments)
        {
            if (!byReference.TryGetValue(payment.Reference, out var record))
            {
                differences.Add((payment.Id, payment.Reference, "MISSING_IN_BILLER", payment.Status.ToString(), "MISSING"));
                continue;
            }
            var normalizedBillerStatus = NormalizeStatus(record.Status);
            // A final settlement result may resolve an Unknown payment after its three biller queries.
            // Unknown is never refunded without this confirmed external outcome.
            if (payment.Status == PaymentStatus.Unknown && _payments != null &&
                payment.Amount == record.Amount &&
                (normalizedBillerStatus is "COMPLETED" or "FAILED"))
            {
                var settlementResult = normalizedBillerStatus == "COMPLETED"
                    ? new BillerPaymentResult(BillerResultStatus.Confirmed, record.BillerReference, Message: "Confirmed by settlement.")
                    : new BillerPaymentResult(BillerResultStatus.Refused, record.BillerReference, Message: "Refused by settlement.");
                await _payments.ApplyBillerResultAsync(payment, settlementResult, actorId, cancellationToken);
            }
            var payLinkStatus = payment.Status.ToString().ToUpperInvariant();
            if (!StatusesMatch(payLinkStatus, normalizedBillerStatus))
                differences.Add((payment.Id, payment.Reference, "STATUS_MISMATCH", payLinkStatus, normalizedBillerStatus));
            if (payment.Amount != record.Amount)
                differences.Add((payment.Id, payment.Reference, "AMOUNT_MISMATCH", payment.Amount.ToString("F2"), record.Amount.ToString("F2")));
        }

        var knownReferences = payments.Select(p => p.Reference).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var record in records.Where(s => !knownReferences.Contains(s.PaymentReference)))
            differences.Add((null, record.PaymentReference, "MISSING_IN_PAYLINK", "MISSING", NormalizeStatus(record.Status)));

        var finalReport = new ReconciliationReport(payments.Count, differences.Count);
        _db.ReconciliationReports.Add(finalReport);
        foreach (var difference in differences)
        {
            _db.ReconciliationDifferences.Add(new ReconciliationDifference(finalReport.Id,
                difference.PaymentId, difference.Reference, difference.Type,
                difference.PayLink, difference.Biller));
        }
        await _db.SaveChangesAsync(cancellationToken);
        return finalReport;
    }

    public async Task<IReadOnlyList<ReconciliationDifference>> GetDifferencesAsync(Guid reportId,
        CancellationToken cancellationToken) =>
        await _db.ReconciliationDifferences.AsNoTracking().Where(d => d.ReportId == reportId)
            .OrderBy(d => d.PaymentReference).ToListAsync(cancellationToken);

    private static string NormalizeStatus(string status) => status.Trim().ToUpperInvariant() switch
    {
        "SUCCESS" or "PAID" or "CONFIRMED" or "COMPLETED" => "COMPLETED",
        "FAILED" or "REFUSED" or "DECLINED" => "FAILED",
        "PENDING" or "UNKNOWN" or "PROCESSING" => "UNKNOWN",
        var other => other
    };
    private static bool StatusesMatch(string payLink, string biller)
    {
        if (payLink == "REFUNDED") return biller == "FAILED" || biller == "REFUNDED";
        return payLink == biller;
    }
}
