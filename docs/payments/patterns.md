# Applying the State Design Pattern to Payment

## 1. The Problem

Before applying the State Design Pattern, payment transition rules were handled using conditional statements (`switch`/`if-else`) inside the `Payment` class. As the number of payment statuses increased, these conditions became harder to maintain and extend. Each status had different rules defining which status the payment could move to.

**Solution:** Apply the State Design Pattern by creating a separate class for each payment state. This separates transition rules into dedicated classes and makes the code easier to maintain.

## 2. Code Before Refactoring

**File:** `src/PayLink.Api/Features/Payments/Models/Payment.cs` — Before

```csharp
using PayLink.Api.Features.Payments.Enums;

namespace PayLink.Api.Features.Payments.Models;

public class Payment
{
    public PaymentStatus Status { get; private set; }
        = PaymentStatus.Initiated;

    public string? FailureReason { get; private set; }

    public DateTime UpdatedAt { get; private set; }
        = DateTime.UtcNow;

    public PaymentStatus TransitionTo(
        PaymentStatus next,
        string? reason = null)
    {
        bool isAllowed = false;

        switch (Status)
        {
            case PaymentStatus.Initiated:
                isAllowed =
                    next == PaymentStatus.FundsHeld ||
                    next == PaymentStatus.Rejected;
                break;

            case PaymentStatus.FundsHeld:
                isAllowed =
                    next == PaymentStatus.SentToBiller;
                break;

            case PaymentStatus.SentToBiller:
                isAllowed =
                    next == PaymentStatus.Completed ||
                    next == PaymentStatus.Failed ||
                    next == PaymentStatus.Unknown;
                break;

            case PaymentStatus.Unknown:
                isAllowed =
                    next == PaymentStatus.Completed ||
                    next == PaymentStatus.Failed;
                break;

            case PaymentStatus.Failed:
                isAllowed =
                    next == PaymentStatus.Refunded;
                break;

            case PaymentStatus.Completed:
            case PaymentStatus.Rejected:
            case PaymentStatus.Refunded:
                isAllowed = false;
                break;
        }

        if (!isAllowed)
        {
            throw new InvalidOperationException(
                $"Illegal payment transition: {Status} -> {next}.");
        }

        PaymentStatus previous = Status;
        Status = next;

        if (!string.IsNullOrWhiteSpace(reason))
            FailureReason = reason;

        UpdatedAt = DateTime.UtcNow;

        return previous;
    }
}
```

## 3. AI Refactoring Prompt and Answer

### 3A. AI Refactoring Prompt

The prompt below gives the AI the original switch-based code, explains the requested refactoring, and specifies the constraints.

**Prompt:**

Context: PayLink, Payment Management module. The system processes payments that move through different statuses: Initiated, FundsHeld, SentToBiller, Completed, Failed, Unknown, Rejected, and Refunded.

Task: Refactor the following C# code to apply the State Design Pattern.

**Input — Original code before refactoring:**

```csharp
using PayLink.Api.Features.Payments.Enums;

namespace PayLink.Api.Features.Payments.Models;

public class Payment
{
    public PaymentStatus Status { get; private set; }
        = PaymentStatus.Initiated;

    public string? FailureReason { get; private set; }

    public DateTime UpdatedAt { get; private set; }
        = DateTime.UtcNow;

    public PaymentStatus TransitionTo(
        PaymentStatus next,
        string? reason = null)
    {
        bool isAllowed = false;

        switch (Status)
        {
            case PaymentStatus.Initiated:
                isAllowed =
                    next == PaymentStatus.FundsHeld ||
                    next == PaymentStatus.Rejected;
                break;

            case PaymentStatus.FundsHeld:
                isAllowed =
                    next == PaymentStatus.SentToBiller;
                break;

            case PaymentStatus.SentToBiller:
                isAllowed =
                    next == PaymentStatus.Completed ||
                    next == PaymentStatus.Failed ||
                    next == PaymentStatus.Unknown;
                break;

            case PaymentStatus.Unknown:
                isAllowed =
                    next == PaymentStatus.Completed ||
                    next == PaymentStatus.Failed;
                break;

            case PaymentStatus.Failed:
                isAllowed =
                    next == PaymentStatus.Refunded;
                break;

            case PaymentStatus.Completed:
            case PaymentStatus.Rejected:
            case PaymentStatus.Refunded:
                isAllowed = false;
                break;
        }

        if (!isAllowed)
        {
            throw new InvalidOperationException(
                $"Illegal payment transition: {Status} -> {next}.");
        }

        PaymentStatus previous = Status;
        Status = next;

        if (!string.IsNullOrWhiteSpace(reason))
            FailureReason = reason;

        UpdatedAt = DateTime.UtcNow;

        return previous;
    }
}
```

And take the folder named `payment` in consideration.

**Constraints:**

1. Apply the State Design Pattern.
2. Create an `IPaymentState` interface.
3. Create a separate concrete class for every payment status.
4. Each state class must define its allowed next transitions.
5. Use a `PaymentStateFactory` to retrieve the appropriate state.
6. Keep the existing payment transition rules unchanged.
7. Preserve the `TransitionTo()` method's validation, status update, failure reason, timestamp, and return behavior.
8. Do not change the existing `PaymentStatus` enum.
9. Use C# and maintain the existing PayLink namespaces.

**Output:** Provide the complete code for every new or modified file, with its file path relative to the Payment folder, then put it in a folder named `PaymentAfterRefactoring`. Explain briefly how the State Design Pattern is applied.

### 3B. AI Refactoring Answer

The refactoring introduces an `IPaymentState` interface, a base class for shared transition validation, separate concrete classes for each payment status, a `PaymentStateFactory`, and an updated `Payment.TransitionTo()` method.

The resulting state classes are:

- `InitiatedState`
- `FundsHeldState`
- `SentToBillerState`
- `UnknownState`
- `CompletedState`
- `FailedState`
- `RejectedState`
- `RefundedState`

**The AI introduced this interface:**

```csharp
public interface IPaymentState
{
    PaymentStatus Status { get; }

    bool CanTransitionTo(PaymentStatus next);
}
```

**It also introduced a base class to share the allowed-transition logic:**

```csharp
public abstract class PaymentStateBase : IPaymentState
{
    private readonly HashSet<PaymentStatus> _allowed;

    protected PaymentStateBase(
        PaymentStatus status,
        params PaymentStatus[] allowed)
    {
        Status = status;
        _allowed = allowed.ToHashSet();
    }

    public PaymentStatus Status { get; }

    public bool CanTransitionTo(PaymentStatus next)
        => _allowed.Contains(next);
}
```

**The `InitiatedState` as an example:**

```csharp
public sealed class InitiatedState : PaymentStateBase
{
    public InitiatedState()
        : base(
            PaymentStatus.Initiated,
            PaymentStatus.FundsHeld,
            PaymentStatus.Rejected)
    {
    }
}
```

**The `Payment` class now validates transitions through:**

```csharp
if (!PaymentStateFactory.From(Status).CanTransitionTo(next))
{
    throw new InvalidOperationException(
        $"Illegal payment transition: {Status} -> {next}.");
}
```

## 4. Critique of the AI Answer

| Issue | Critique |
|---|---|
| Incomplete classic State Pattern | The `Payment` class still stores a `PaymentStatus` enum rather than an actual current state object. |
| Limited state behavior | The state classes only validate transitions; they do not implement different payment operations. |
| Base class | `PaymentStateBase` is useful because it avoids repeating the same transition-validation logic in every state class. |
| Factory | `PaymentStateFactory` simplifies retrieving state objects, but adds another component to maintain. |
| Potential unnecessary complexity | For a small number of simple transitions, a switch statement might be sufficient. |

### Potential Risk

The factory uses a dictionary lookup: `PaymentStateFactory.From(status)` returns `States[status]`. If an invalid enum value is supplied, the dictionary lookup throws a `KeyNotFoundException`. A safer implementation could use `TryGetValue` and throw a more descriptive exception.

### Main Criticism

The AI applied a simplified version of the State Pattern rather than the full classic implementation. It separates transition rules into classes, but the `Payment` entity still controls the status through its enum. This is not necessarily a problem for PayLink because the goal was to organize and validate payment transitions without unnecessarily changing the existing payment architecture.

## 5. Final Code

The following is the final refactored implementation discussed above. It preserves the transition rules and uses state objects to validate them.

### File 1: `src/PayLink.Api/Features/Payments/States/IPaymentState.cs`

```csharp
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

    protected PaymentStateBase(
        PaymentStatus status,
        params PaymentStatus[] allowed)
    {
        Status = status;
        _allowed = allowed.ToHashSet();
    }

    public PaymentStatus Status { get; }

    public bool CanTransitionTo(PaymentStatus next)
        => _allowed.Contains(next);
}

public sealed class InitiatedState : PaymentStateBase
{
    public InitiatedState()
        : base(
            PaymentStatus.Initiated,
            PaymentStatus.FundsHeld,
            PaymentStatus.Rejected)
    {
    }
}

public sealed class FundsHeldState : PaymentStateBase
{
    public FundsHeldState()
        : base(
            PaymentStatus.FundsHeld,
            PaymentStatus.SentToBiller)
    {
    }
}

public sealed class SentToBillerState : PaymentStateBase
{
    public SentToBillerState()
        : base(
            PaymentStatus.SentToBiller,
            PaymentStatus.Completed,
            PaymentStatus.Failed,
            PaymentStatus.Unknown)
    {
    }
}

public sealed class UnknownState : PaymentStateBase
{
    public UnknownState()
        : base(
            PaymentStatus.Unknown,
            PaymentStatus.Completed,
            PaymentStatus.Failed)
    {
    }
}

public sealed class CompletedState : PaymentStateBase
{
    public CompletedState()
        : base(PaymentStatus.Completed)
    {
    }
}

public sealed class FailedState : PaymentStateBase
{
    public FailedState()
        : base(
            PaymentStatus.Failed,
            PaymentStatus.Refunded)
    {
    }
}

public sealed class RejectedState : PaymentStateBase
{
    public RejectedState()
        : base(PaymentStatus.Rejected)
    {
    }
}

public sealed class RefundedState : PaymentStateBase
{
    public RefundedState()
        : base(PaymentStatus.Refunded)
    {
    }
}

public static class PaymentStateFactory
{
    private static readonly IReadOnlyDictionary<
        PaymentStatus, IPaymentState> States =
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

    public static IPaymentState From(PaymentStatus status)
        => States[status];
}
```

### File 2: `src/PayLink.Api/Features/Payments/Models/Payment.cs`

The example below shows the transition-related portion of `Payment.cs` and the existing payment properties and constructor shown in the earlier discussion.

```csharp
using PayLink.Api.Features.Payments.Enums;
using PayLink.Api.Features.Payments.States;

namespace PayLink.Api.Features.Payments.Models;

public class Payment
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    public string Reference { get; private set; } = string.Empty;

    public Guid CustomerId { get; private set; }

    public Guid? AgentId { get; private set; }

    public Guid ServiceId { get; private set; }

    public Guid WalletId { get; private set; }

    public string BillerCode { get; private set; } = string.Empty;

    public string BillerAccountRef { get; private set; } = string.Empty;

    public decimal Amount { get; private set; }

    public decimal Fee { get; private set; }

    public decimal Total { get; private set; }

    public PaymentStatus Status { get; private set; }
        = PaymentStatus.Initiated;

    public string? FailureReason { get; private set; }

    public DateTime CreatedAt { get; private set; }
        = DateTime.UtcNow;

    public DateTime UpdatedAt { get; private set; }
        = DateTime.UtcNow;

    private Payment() { }

    public Payment(
        Guid customerId,
        Guid? agentId,
        Guid serviceId,
        Guid walletId,
        string billerCode,
        string billerAccountRef,
        decimal amount,
        decimal fee)
    {
        if (customerId == Guid.Empty ||
            serviceId == Guid.Empty ||
            walletId == Guid.Empty)
            throw new ArgumentException(
                "Customer, service and wallet are required.");

        if (amount <= 0m ||
            amount > 9999999999999999.99m ||
            amount != decimal.Round(amount, 2))
            throw new ArgumentOutOfRangeException(
                nameof(amount),
                "Payment amount must be between 5 and 10,000 EGP.");

        if (fee < 0m ||
            fee != decimal.Round(fee, 2))
            throw new ArgumentOutOfRangeException(
                nameof(fee),
                "Fee must be a non-negative two-decimal amount.");

        if (string.IsNullOrWhiteSpace(billerCode) ||
            string.IsNullOrWhiteSpace(billerAccountRef))
            throw new ArgumentException(
                "Biller code and account reference are required.");

        CustomerId = customerId;
        AgentId = agentId;
        ServiceId = serviceId;
        WalletId = walletId;
        BillerCode = billerCode.Trim();
        BillerAccountRef = billerAccountRef.Trim();
        Amount = amount;
        Fee = fee;
        Total = amount + fee;

        Reference =
            $"PL-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid():N}"
            [..28].ToUpperInvariant();
    }

    public PaymentStatus TransitionTo(
        PaymentStatus next,
        string? reason = null)
    {
        if (!PaymentStateFactory.From(Status)
            .CanTransitionTo(next))
        {
            throw new InvalidOperationException(
                $"Illegal payment transition: {Status} -> {next}.");
        }

        var previous = Status;
        Status = next;

        if (!string.IsNullOrWhiteSpace(reason))
            FailureReason = reason;

        UpdatedAt = DateTime.UtcNow;

        return previous;
    }
}
```