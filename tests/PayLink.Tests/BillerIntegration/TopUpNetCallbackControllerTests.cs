using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PayLink.Api.Integrations.Billers;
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
        const string secret = "test-topupnet-secret";
        var controller = new TopUpNetCallbackController(db, sink,
            NullLogger<TopUpNetCallbackController>.Instance,
            Options.Create(new BillerAdapterOptions { TopUpNetCallbackSecret = secret }));
        var callback = new TopUpNetCallback("evt-1", "PAY-1", "success", "TUN-1");
        var signature = TopUpNetCallbackSignature.Compute(callback, secret);

        var first = await controller.Receive(callback, default, signature);
        var secondCallback = callback with { EventId = "evt-2" };
        var second = await controller.Receive(secondCallback, default,
            TopUpNetCallbackSignature.Compute(secondCallback, secret));

        Assert.IsType<AcceptedResult>(first);
        Assert.IsType<OkObjectResult>(second);
        Assert.Equal(1, sink.Calls);
        var receipt = Assert.Single(db.BillerCallbackReceipts);
        Assert.True(receipt.Processed);
    }

    [Fact]
    public async Task MissingOrInvalidSignature_IsRejectedBeforeDispatch()
    {
        var options = new DbContextOptionsBuilder<PayLinkDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new PayLinkDbContext(options);
        var sink = new CountingSink();
        const string secret = "test-topupnet-secret";
        var controller = new TopUpNetCallbackController(db, sink,
            NullLogger<TopUpNetCallbackController>.Instance,
            Options.Create(new BillerAdapterOptions { TopUpNetCallbackSecret = secret }));
        var callback = new TopUpNetCallback("evt-1", "PAY-1", "success", "TUN-1");

        var missing = await controller.Receive(callback, default);
        var invalid = await controller.Receive(callback with { EventId = "evt-2" }, default, "invalid");

        Assert.IsType<UnauthorizedObjectResult>(missing);
        Assert.IsType<UnauthorizedObjectResult>(invalid);
        Assert.Equal(0, sink.Calls);
        Assert.Empty(db.BillerCallbackReceipts);
    }

    private sealed class CountingSink : ITopUpNetCallbackSink
    {
        public int Calls { get; private set; }
        public Task<bool> HandleAsync(TopUpNetCallback callback, CancellationToken cancellationToken)
        { Calls++; return Task.FromResult(true); }
    }
}
