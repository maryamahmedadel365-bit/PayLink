namespace PayLink.Api.Features.Payments.Models;

public class ReconciliationReport
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public DateTime RunDate { get; private set; } = DateTime.UtcNow;
    public int TotalChecked { get; private set; }
    public int TotalDifferences { get; private set; }
    private ReconciliationReport() { }
    public ReconciliationReport(int checkedCount, int differenceCount)
    { TotalChecked = checkedCount; TotalDifferences = differenceCount; }
}
