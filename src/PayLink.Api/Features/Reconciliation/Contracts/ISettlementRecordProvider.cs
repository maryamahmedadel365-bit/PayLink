using PayLink.Api.Features.Reconciliation.Models;

namespace PayLink.Api.Features.Reconciliation.Contracts;

public sealed record SettlementImportResult(Guid FileId, string FileName,
    DateTime ImportedAt, int RecordCount);

public interface ISettlementRecordProvider
{
    Task<SettlementImportResult> ImportAsync(string fileName, TextReader reader, CancellationToken ct);
    Task<IReadOnlyList<SettlementRecord>> GetRecordsAsync(Guid fileId, CancellationToken ct);
}
