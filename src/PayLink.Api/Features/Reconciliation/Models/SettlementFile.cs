namespace PayLink.Api.Features.Reconciliation.Models;

public sealed class SettlementFile
{
    public Guid Id { get; set; }
    public string FileName { get; set; } = "";
    public DateTime ImportedAt { get; set; }
    public int RecordCount { get; set; }
    public List<SettlementRecordRow> Records { get; set; } = [];
}
