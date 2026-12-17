using Microsoft.EntityFrameworkCore;
using PayLink.Api.Features.Reconciliation.Contracts;
using PayLink.Api.Features.Reconciliation.Models;
using PayLink.Api.Infrastructure.Persistence;

namespace PayLink.Api.Features.Reconciliation.Services;

public sealed class SettlementIngestionService(PayLinkDbContext db, SettlementCsvParser parser)
    : ISettlementRecordProvider
{
    public async Task<SettlementImportResult> ImportAsync(
        string fileName,
        TextReader reader,
        CancellationToken ct)
    {
        // Parse the entire file before writing anything: malformed files never create partial imports.
        var normalized = parser.Parse(reader);

        var fileId = Guid.NewGuid();

        var file = new SettlementFile
        {
            Id = fileId,
            FileName = Path.GetFileName(fileName),
            ImportedAt = DateTime.UtcNow,
            RecordCount = normalized.Count,
            Records = normalized.Select(x => new SettlementRecordRow
            {
                Id = Guid.NewGuid(),
                SettlementFileId = fileId,
                PaymentReference = x.PaymentReference,
                BillerCode = x.BillerCode,
                Status = x.Status,
                Amount = x.Amount,
                Currency = x.Currency,
                BillerReference = x.BillerReference,
                SettledAt = x.SettledAt
            }).ToList()
        };

        db.SettlementFiles.Add(file);
        await db.SaveChangesAsync(ct);

        return new SettlementImportResult(
            file.Id,
            file.FileName,
            file.ImportedAt,
            file.RecordCount);
    }

    public async Task<IReadOnlyList<SettlementRecord>> GetRecordsAsync(
        Guid fileId,
        CancellationToken ct)
    {
        var rows = await db.SettlementRecordRows
            .AsNoTracking()
            .Where(x => x.SettlementFileId == fileId)
            .OrderBy(x => x.SettledAt)
            .ToListAsync(ct);

        return rows.Select(x => new SettlementRecord(
            x.PaymentReference,
            x.BillerCode,
            x.Status,
            x.Amount,
            x.Currency,
            x.BillerReference,
            x.SettledAt)).ToList();
    }
}
