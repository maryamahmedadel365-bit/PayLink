using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using PayLink.Api.Features.BillerCatalog.Models;
using PayLink.Api.Infrastructure.Persistence;
using PayLink.Api.Integrations.Billers.TopUpNet;

namespace PayLink.Tests.BillerIntegration;

public sealed class TopUpNetCallbackControllerTests
{
    [Fact]
    public async Task SameReferenceAndStatus_IsDispatchedOnlyOnce()
    {
        var options = new DbContextOptionsBuilder<PayLinkDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new PayLinkDbContext(options);
        var sink = new CountingSink();
        var controller = new TopUpNetCallbackController(db, sink,
            NullLogger<TopUpNetCallbackController>.Instance);
        var callback = new TopUpNetCallback("evt-1", "PAY-1", "success", "TUN-1");

        var first = await controller.Receive(callback, default);
        var second = await controller.Receive(callback with { EventId = "evt-2" }, default);

        Assert.IsType<AcceptedResult>(first);
        Assert.IsType<OkObjectResult>(second);
        Assert.Equal(1, sink.Calls);
        var receipt = Assert.Single(db.BillerCallbackReceipts);
        Assert.True(receipt.Processed);
    }

    private sealed class CountingSink : ITopUpNetCallbackSink
    {
        public int Calls { get; private set; }
        public Task<bool> HandleAsync(TopUpNetCallback callback, CancellationToken cancellationToken)
        { Calls++; return Task.FromResult(true); }
    }
}
