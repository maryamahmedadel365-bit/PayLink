using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using PayLink.Api.Infrastructure.Persistence;
using PayLink.Api.Features.BillerCatalog.Models;

namespace PayLink.Api.Integrations.Billers.TopUpNet;

[ApiController]
[Route("api/biller-callbacks/topupnet")]
public sealed class TopUpNetCallbackController(PayLinkDbContext db, ITopUpNetCallbackSink sink,
    ILogger<TopUpNetCallbackController> logger, IOptions<BillerAdapterOptions> options) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Receive(TopUpNetCallback callback, CancellationToken ct,
        [FromHeader(Name = "X-TopUpNet-Signature")] string? signature = null)
    {
        if (string.IsNullOrWhiteSpace(callback.EventId) ||
            string.IsNullOrWhiteSpace(callback.TransactionReference) ||
            callback.Status is not ("success" or "failed"))
            return BadRequest(new { error = "A valid eventId, transactionReference and success/failed status are required." });

        if (!TopUpNetCallbackSignature.IsValid(callback, signature, options.Value.TopUpNetCallbackSecret))
            return Unauthorized(new { error = "Invalid TopUpNet callback signature." });

        var eventReceipt = await db.BillerCallbackReceipts
            .FirstOrDefaultAsync(x => x.EventId == callback.EventId, ct);
        if (eventReceipt is not null &&
            (eventReceipt.TransactionReference != callback.TransactionReference ||
             eventReceipt.Status != callback.Status))
            return Conflict(new { error = "The callback event ID was already used for a different result." });

        var receipt = eventReceipt ?? await db.BillerCallbackReceipts.FirstOrDefaultAsync(x =>
            x.TransactionReference == callback.TransactionReference && x.Status == callback.Status, ct);

        if (receipt is null)
        {
            receipt = new BillerCallbackReceipt
            {
                Id = Guid.NewGuid(),
                EventId = callback.EventId,
                TransactionReference = callback.TransactionReference,
                Status = callback.Status,
                ReceivedAt = DateTime.UtcNow,
                Processed = false
            };
            db.BillerCallbackReceipts.Add(receipt);
            try { await db.SaveChangesAsync(ct); }
            catch (DbUpdateException ex) when
                (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                logger.LogInformation("Concurrent duplicate TopUpNet callback for {Reference} ignored.",
                    callback.TransactionReference);
                return Ok(new { accepted = true, duplicate = true });
            }
        }
        else if (receipt.Processed)
        {
            logger.LogInformation("Duplicate TopUpNet callback {EventId} ignored.", callback.EventId);
            return Ok(new { accepted = true, duplicate = true });
        }

        // A previously stored but unprocessed receipt is retried if the sink failed last time.
        try
        {
            var matched = await sink.HandleAsync(callback, ct);
            receipt.Processed = true;
            await db.SaveChangesAsync(ct);
            if (!matched)
                logger.LogWarning("TopUpNet callback for unknown payment reference {Reference} was ignored.",
                    callback.TransactionReference);
            return Accepted(new { accepted = true, duplicate = false, matched });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "TopUpNet callback processing failed for {Reference}; retry is safe.",
                callback.TransactionReference);
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { error = "Callback processing failed; provider may retry safely." });
        }
    }
}
