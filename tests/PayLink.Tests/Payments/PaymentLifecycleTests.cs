using PayLink.Api.Features.Payments.Enums;
using PayLink.Api.Features.Payments.Models;

namespace PayLink.Tests.Payments;

public class PaymentLifecycleTests
{
    private static Payment CreatePayment() => new(
        Guid.NewGuid(), null, null, Guid.NewGuid(), Guid.NewGuid(),
        "ELECTROCO", "METER-100", 100m, 2.50m);

    [Fact]
    public void Payment_CanFollowTheSuccessfulLifecycle()
    {
        var payment = CreatePayment();
        Assert.Equal(PaymentStatus.Initiated, payment.Status);
        payment.TransitionTo(PaymentStatus.FundsHeld);
        payment.TransitionTo(PaymentStatus.SentToBiller);
        payment.TransitionTo(PaymentStatus.Completed);
        Assert.Equal(PaymentStatus.Completed, payment.Status);
    }

    [Theory]
    [InlineData(PaymentStatus.Completed)]
    [InlineData(PaymentStatus.Failed)]
    [InlineData(PaymentStatus.Unknown)]
    [InlineData(PaymentStatus.Refunded)]
    public void Initiated_CannotJumpToArbitraryTerminalOrIntermediateState(PaymentStatus target)
    {
        if (target == PaymentStatus.Failed || target == PaymentStatus.Completed ||
            target == PaymentStatus.Unknown || target == PaymentStatus.Refunded)
        {
            var payment = CreatePayment();
            Assert.Throws<InvalidOperationException>(() => payment.TransitionTo(target));
        }
    }

    [Fact]
    public void Unknown_CanBecomeFailedOnlyAfterConfirmedRefusal()
    {
        var payment = CreatePayment();
        payment.TransitionTo(PaymentStatus.FundsHeld);
        payment.TransitionTo(PaymentStatus.SentToBiller);
        payment.TransitionTo(PaymentStatus.Unknown);
        payment.TransitionTo(PaymentStatus.Failed, "Biller refused");
        payment.TransitionTo(PaymentStatus.Refunded);
        Assert.Equal(PaymentStatus.Refunded, payment.Status);
    }

    [Fact]
    public void Unknown_CannotBeRefundedDirectly()
    {
        var payment = CreatePayment();
        payment.TransitionTo(PaymentStatus.FundsHeld);
        payment.TransitionTo(PaymentStatus.SentToBiller);
        payment.TransitionTo(PaymentStatus.Unknown);
        Assert.Throws<InvalidOperationException>(() => payment.TransitionTo(PaymentStatus.Refunded));
    }
}
