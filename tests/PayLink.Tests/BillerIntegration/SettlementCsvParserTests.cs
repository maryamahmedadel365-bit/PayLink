using PayLink.Api.Features.Reconciliation.Services;

namespace PayLink.Tests.BillerIntegration;

public sealed class SettlementCsvParserTests
{
    [Fact]
    public void Parse_NormalizesSettlementRow()
    {
        const string csv = "payment_reference,biller_code,status,amount,currency,settled_at,biller_reference\n" +
            "PAY-1,electroco,SUCCESS,352.50,egp,2026-12-14T10:00:00Z,ECO-1";
        var records = new SettlementCsvParser().Parse(new StringReader(csv));
        var row = Assert.Single(records);
        Assert.Equal("PAY-1", row.PaymentReference);
        Assert.Equal("ELECTROCO", row.BillerCode);
        Assert.Equal("SUCCESS", row.Status);
        Assert.Equal(352.50m, row.Amount);
        Assert.Equal("EGP", row.Currency);
        Assert.Equal("ECO-1", row.BillerReference);
    }

    [Fact]
    public void Parse_RejectsMissingRequiredColumn()
    {
        Assert.Throws<FormatException>(() =>
            new SettlementCsvParser().Parse(new StringReader("payment_reference,amount\nP1,2")));
    }

    [Fact]
    public void Parse_RejectsUnsupportedStatus()
    {
        const string csv = "payment_reference,biller_code,status,amount,currency,settled_at\n" +
            "PAY-1,AQUACO,UNKNOWN,2.00,EGP,2026-12-14";
        Assert.Throws<FormatException>(() =>
            new SettlementCsvParser().Parse(new StringReader(csv)));
    }
}
