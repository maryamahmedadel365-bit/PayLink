using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PayLink.Api.Features.Reconciliation.Contracts;

namespace PayLink.Api.Features.Reconciliation.Controllers;

[ApiController]
[Route("api/reconciliation/settlements")]
public sealed class SettlementIngestionController(ISettlementRecordProvider settlements) : ControllerBase
{
    [Authorize(Roles = "Admin,Support")]
    [HttpPost("ingest")]
    [RequestSizeLimit(10_000_000)]
    public async Task<IActionResult> Ingest(IFormFile file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { error = "A CSV settlement file is required." });
        if (!Path.GetExtension(file.FileName).Equals(".csv", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { error = "Only CSV settlement files are accepted." });
        try
        {
            using var stream = file.OpenReadStream();
            using var reader = new StreamReader(stream);
            var result = await settlements.ImportAsync(file.FileName, reader, ct);
            return CreatedAtAction(nameof(GetRecords), new { fileId = result.FileId }, result);
        }
        catch (FormatException ex) { return BadRequest(new { error = ex.Message }); }
    }

    [Authorize(Roles = "Admin,Support")]
    [HttpGet("{fileId:guid}/records")]
    public async Task<IActionResult> GetRecords(Guid fileId, CancellationToken ct)
    {
        var records = await settlements.GetRecordsAsync(fileId, ct);
        return records.Count == 0 ? NotFound() : Ok(records);
    }
}
