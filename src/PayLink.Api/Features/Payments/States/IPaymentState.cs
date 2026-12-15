using PayLink.Api.Features.Payments.Enums;

namespace PayLink.Api.Features.Payments.States;

public interface IPaymentState
{
    PaymentStatus Status { get; }
    bool CanTransitionTo(PaymentStatus next);
}

public abstract class PaymentStateBase : IPaymentState
{
    private readonly HashSet<PaymentStatus> _allowed;
    protected PaymentStateBase(PaymentStatus status, params PaymentStatus[] allowed)
    {
        Status = status;
        _allowed = allowed.ToHashSet();
    }
    public PaymentStatus Status { get; }
    public bool CanTransitionTo(PaymentStatus next) => _allowed.Contains(next);
}

public sealed class InitiatedState : PaymentStateBase
{
    public InitiatedState() : base(PaymentStatus.Initiated, PaymentStatus.FundsHeld, PaymentStatus.Rejected) { }
}
public sealed class FundsHeldState : PaymentStateBase
{
    public FundsHeldState() : base(PaymentStatus.FundsHeld, PaymentStatus.SentToBiller) { }
}
public sealed class SentToBillerState : PaymentStateBase
{
    public SentToBillerState() : base(PaymentStatus.SentToBiller, PaymentStatus.Completed, PaymentStatus.Failed, PaymentStatus.Unknown) { }
}
public sealed class UnknownState : PaymentStateBase
{
    public UnknownState() : base(PaymentStatus.Unknown, PaymentStatus.Completed, PaymentStatus.Failed) { }
}
public sealed class CompletedState : PaymentStateBase
{
    public CompletedState() : base(PaymentStatus.Completed) { }
}
public sealed class FailedState : PaymentStateBase
{
    public FailedState() : base(PaymentStatus.Failed, PaymentStatus.Refunded) { }
}
public sealed class RejectedState : PaymentStateBase
{
    public RejectedState() : base(PaymentStatus.Rejected) { }
}
public sealed class RefundedState : PaymentStateBase
{
    public RefundedState() : base(PaymentStatus.Refunded) { }
}

public static class PaymentStateFactory
{
    private static readonly IReadOnlyDictionary<PaymentStatus, IPaymentState> States =
        new Dictionary<PaymentStatus, IPaymentState>
        {
            [PaymentStatus.Initiated] = new InitiatedState(),
            [PaymentStatus.FundsHeld] = new FundsHeldState(),
            [PaymentStatus.SentToBiller] = new SentToBillerState(),
            [PaymentStatus.Unknown] = new UnknownState(),
            [PaymentStatus.Completed] = new CompletedState(),
            [PaymentStatus.Failed] = new FailedState(),
            [PaymentStatus.Rejected] = new RejectedState(),
            [PaymentStatus.Refunded] = new RefundedState()
        };

    public static IPaymentState From(PaymentStatus status) => States[status];
}
