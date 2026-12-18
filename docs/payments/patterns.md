# Person 2 pattern contribution

## 1. State Pattern — Payment lifecycle

**Problem:** A payment must follow only the transitions in the Phase 1 payment state diagram. Scattering status checks through the orchestrator risks illegal transitions such as Unknown → Refunded or Completed → Failed.

**Before (illustrative alternative, not a claim about committed code):**

```csharp
if (payment.Status == PaymentStatus.Unknown)
{
    payment.Status = PaymentStatus.Refunded; // unsafe: timeout is not proof of failure
}
```

**AI prompt (reconstructed summary, not verbatim):** Design a small State pattern for the PayLink payment lifecycle in C# using the exact states and legal transitions from `docs/design/paymentStateDiagram.puml`. Unknown must only resolve after a confirmed biller result. Keep EF persistence straightforward.

**Answer summary:** State objects expose their status and allowed next states. A factory returns the state object for the persisted enum. `Payment.TransitionTo` asks the current state whether the requested transition is legal before changing status.

**Critique:** Persisting a polymorphic object graph in EF would add complexity without benefit. The final design persists the enum and reconstructs a stateless state object through `PaymentStateFactory`. This keeps the database simple while preserving state-specific transition rules. The orchestrator still owns side effects such as wallet capture/release; state objects only validate legal transitions.

**Final code:** `Features/Payments/States/IPaymentState.cs`, `Features/Payments/Models/Payment.cs`, `Features/Payments/Models/PaymentTransition.cs`.

## 2. Chain of Responsibility — Fraud checks

**Problem:** Payment eligibility has independent checks: blocked account, single-payment bounds, daily limit and velocity. A monolithic conditional becomes difficult to extend and test.

**Before (illustrative):**

```csharp
if (accountBlocked || amount > limit || dailyTotal + amount > dailyLimit || tooManyPayments)
    return Reject();
```

**AI prompt (reconstructed summary, not verbatim):** Refactor PayLink fraud checks into an ordered Chain of Responsibility. Each rule should return an allow/deny decision with a clear reason, stop at the first failure, use the brief's configured limits, and block an account for 10 minutes after more than five payments in 60 seconds.

**Answer summary:** `FraudCheckService` iterates registered `IFraudRule` implementations and stops at the first denial. Rules are independently registered with dependency injection.

**Critique:** The chain must preserve order: check current account status before evaluating velocity; velocity then applies a 10-minute block for subsequent attempts. A velocity denial also rejects the current payment. Limits are fixed to the brief (5–10,000 EGP per payment; 5,000 EGP basic daily; 30,000 EGP verified daily). A future configuration module should externalize these values rather than duplicate them.

**Final code:** `Features/Payments/Fraud/`.

| Pattern | Folder | Evidence |
|---|---|---|
| State | `Features/Payments/States` | Legal transition validation; illegal transitions throw |
| Chain of Responsibility | `Features/Payments/Fraud` | Ordered rules stop at first denial |

Use actual prompt text and actual reviewer feedback in the final report if available. The prompts above are reconstructed summaries, not verbatim prompt-history evidence.
