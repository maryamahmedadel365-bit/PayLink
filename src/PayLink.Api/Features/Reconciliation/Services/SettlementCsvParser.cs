using System.Globalization;
using PayLink.Api.Features.Reconciliation.Models;

namespace PayLink.Api.Features.Reconciliation.Services;

/// <summary>Normalizes biller CSV rows into the stable record consumed by Person 2.</summary>
public sealed class SettlementCsvParser
{
    private static readonly string[] RequiredHeaders =
        ["payment_reference", "biller_code", "status", "amount", "currency", "settled_at"];

    public IReadOnlyList<SettlementRecord> Parse(TextReader reader)
    {
        var headerLine = reader.ReadLine() ?? throw new FormatException("Settlement file is empty.");
        var headers = SplitCsv(headerLine).Select(x => x.Trim().ToLowerInvariant()).ToArray();
        var indexes = RequiredHeaders.ToDictionary(x => x, x => Array.IndexOf(headers, x));
        indexes["biller_reference"] = Array.IndexOf(headers, "biller_reference");
        var missing = RequiredHeaders.Where(x => indexes[x] < 0).ToArray();
        if (missing.Length > 0) throw new FormatException($"Missing settlement columns: {string.Join(", ", missing)}.");

        var records = new List<SettlementRecord>();
        string? line; var lineNumber = 1;
        while ((line = reader.ReadLine()) is not null)
        {
            lineNumber++;
            if (string.IsNullOrWhiteSpace(line)) continue;
            var cells = SplitCsv(line);
            string Get(string key) => indexes[key] < cells.Count ? cells[indexes[key]].Trim() :
                throw new FormatException($"Line {lineNumber}: missing {key}.");
            if (!decimal.TryParse(Get("amount"), NumberStyles.Number, CultureInfo.InvariantCulture, out var amount) ||
                amount < 0 || decimal.Round(amount, 2) != amount)
                throw new FormatException($"Line {lineNumber}: invalid amount.");
            if (!DateTime.TryParse(Get("settled_at"), CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var settledAt))
                throw new FormatException($"Line {lineNumber}: invalid settled_at.");
            var status = Get("status").ToUpperInvariant();
            if (status is not ("SUCCESS" or "FAILED" or "PENDING"))
                throw new FormatException($"Line {lineNumber}: unsupported status '{status}'.");
            records.Add(new SettlementRecord(Get("payment_reference"), Get("biller_code").ToUpperInvariant(),
                status, amount, Get("currency").ToUpperInvariant(),
                indexes.TryGetValue("biller_reference", out var refIndex) && refIndex >= 0 && refIndex < cells.Count
                    ? cells[refIndex].Trim() : null, settledAt));
        }
        return records;
    }

    private static List<string> SplitCsv(string line)
    {
        var result = new List<string>(); var value = new System.Text.StringBuilder(); var quoted = false;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (c == '"')
            {
                if (quoted && i + 1 < line.Length && line[i + 1] == '"') { value.Append('"'); i++; }
                else quoted = !quoted;
            }
            else if (c == ',' && !quoted) { result.Add(value.ToString()); value.Clear(); }
            else value.Append(c);
        }
        if (quoted) throw new FormatException("CSV contains an unterminated quoted field.");
        result.Add(value.ToString()); return result;
    }
}
