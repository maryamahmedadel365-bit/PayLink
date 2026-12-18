using PayLink.Api.Features.Payments.Models;

namespace PayLink.Tests.Payments;

public sealed class PaymentDispatchTests
{
    [Fact]
    public void Dispatch_TransitionsThroughProcessingAndRetrySafely()
    {
        var dispatch = new PaymentDispatch(Guid.NewGuid(), Guid.NewGuid());
        var claimedAt = DateTime.UtcNow;

        dispatch.MarkProcessing(claimedAt);
        Assert.Equal(PaymentDispatchStatus.Processing, dispatch.Status);
        Assert.Equal(claimedAt, dispatch.ClaimedAtUtc);

        dispatch.ScheduleRetry(claimedAt.AddSeconds(5), "temporary failure");
        Assert.Equal(PaymentDispatchStatus.Pending, dispatch.Status);
        Assert.Equal(1, dispatch.Attempts);
        Assert.Null(dispatch.ClaimedAtUtc);

        dispatch.MarkProcessing(claimedAt.AddSeconds(6));
        dispatch.MarkCompleted(claimedAt.AddSeconds(7));
        Assert.Equal(PaymentDispatchStatus.Completed, dispatch.Status);
        Assert.Null(dispatch.ClaimedAtUtc);
    }
}
