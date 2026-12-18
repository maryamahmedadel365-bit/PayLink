using Microsoft.EntityFrameworkCore;
using PayLink.Api.Features.Reconciliation.Services;
using PayLink.Api.Infrastructure.Persistence;

namespace PayLink.Tests.BillerIntegration;

public sealed class SettlementIngestionServiceTests
{
    [Fact]
    public async Task ImportAsync_PersistsNormalizedRowsAndReturnsStableRecords()
    {
        var options = new DbContextOptionsBuilder<PayLinkDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new PayLinkDbContext(options);
        var service = new SettlementIngestionService(db, new SettlementCsvParser());
        const string csv = "payment_reference,biller_code,status,amount,currency,settled_at\n" +
            "PAY-10,AQUACO,FAILED,75.25,EGP,2026-12-14T10:00:00Z";

        var imported = await service.ImportAsync("aqua-settlement.csv", new StringReader(csv), default);
        var records = await service.GetRecordsAsync(imported.FileId, default);

        Assert.Equal(1, imported.RecordCount);
        Assert.Equal("aqua-settlement.csv", imported.FileName);
        Assert.Equal("PAY-10", Assert.Single(records).PaymentReference);
        Assert.Equal("AQUACO", records[0].BillerCode);
        Assert.Single(db.SettlementFiles);
        Assert.Single(db.SettlementRecordRows);
    }

    [Fact]
    public async Task ImportAsync_InvalidFileDoesNotPersistPartialImport()
    {
        var options = new DbContextOptionsBuilder<PayLinkDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new PayLinkDbContext(options);
        var service = new SettlementIngestionService(db, new SettlementCsvParser());
        const string csv = "payment_reference,biller_code,status,amount,currency,settled_at\n" +
            "PAY-10,AQUACO,UNKNOWN,75.25,EGP,2026-12-14T10:00:00Z";

        await Assert.ThrowsAsync<FormatException>(() =>
            service.ImportAsync("invalid.csv", new StringReader(csv), default));
        Assert.Empty(db.SettlementFiles);
        Assert.Empty(db.SettlementRecords);
    }
}
