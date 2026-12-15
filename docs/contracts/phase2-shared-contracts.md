# PayLink Phase 2 Shared Contracts

This document defines the contracts shared by the Phase 2 feature owners. It is
the integration reference for Accounts and Wallet, Payment Processing, Biller
Integration, Fees and Commissions, Notifications, and Messaging.

## 1. Ownership

| Area | Owner | Public dependency |
| --- | --- | --- |
| Accounts and Wallet | Member 1 | `IAccountService`, `IWalletService` |
| Payment Processing | Member 2 | Wallet, biller, fee, and event contracts |
| Biller Catalog and Integration | Member 3 | Stable biller adapter and settlement contracts |
| Fees and Commissions | Member 4 | Payment data and wallet commission credit |
| Notifications and Eventing | Member 4 | Payment events |
| CI/CD and Compose integration | Member 4 | All runnable modules |

Modules must use another module's public interface. They must not access another
module's private services, repositories, or database implementation directly.

## 2. Money and currency

- All money is represented by `decimal`.
- The project currency is EGP.
- `double` and `float` must not be used for money.
- Persisted monetary columns use `numeric(18,2)`.
- Money values are rounded to two decimal places at business boundaries.
- Wallet balances are derived from ledger entries; no module directly overwrites
  an available or held balance.

The existing shared money implementation is:

```text
src/PayLink.Api/Features/AccountsWallet/ValueObjects/Money.cs
```

## 3. Payment states

The allowed payment states are:

```text
Initiated, FundsHeld, SentToBiller, Completed,
Failed, Unknown, Rejected, Refunded
```

Allowed transitions:

```text
Initiated   -> FundsHeld | Rejected
FundsHeld   -> SentToBiller
SentToBiller -> Completed | Failed | Unknown
Unknown     -> Completed | Failed
Failed      -> Refunded
```

`Completed`, `Rejected`, and `Refunded` are final states. An `Unknown` payment
must not be refunded automatically.

## 4. Payment data

Payment processing owns the payment entity. Other modules consume the following
stable data contract:

```csharp
public sealed record PaymentSummary(
    Guid PaymentId,
    string PaymentReference,
    Guid CustomerId,
    Guid? AgentId,
    Guid BillerId,
    Guid BillerServiceId,
    decimal BillAmount,
    decimal ServiceFee,
    decimal TotalAmount,
    string Currency,
    string Status,
    DateTimeOffset OccurredAt);
```

The payment reference is the idempotency and audit reference used across module
boundaries. Payment ownership and authorization remain with Payment Processing.

## 5. Wallet integration

Fees and Commissions must use the existing wallet contract:

```csharp
Task<bool> ReserveAsync(
    Guid walletId,
    decimal amount,
    Guid paymentId,
    Guid actorId);

Task CaptureAsync(Guid paymentId, Guid actorId);

Task ReleaseAsync(Guid paymentId, Guid actorId);

Task CreditCommissionAsync(
    Guid agentWalletId,
    decimal amount,
    Guid paymentId,
    Guid actorId);
```

The implementation is owned by Member 1 in:

```text
src/PayLink.Api/Features/AccountsWallet/Interfaces/IWalletService.cs
```

Commission rules:

- Commission is calculated by Fees and Commissions from a trusted
  `PaymentCompletedEvent` published by Payment Processing.
- Commission uses the configured `AgentCommissionRate`, which defaults to 40%
  for the assignment rules.
- The commission service does not accept payment status or commission amount
  from an HTTP caller.
- Commission is credited only after the payment is completed and its hold is
  captured.
- Failed, rejected, and unresolved unknown payments receive no commission.
- A zero-fee promotion must not create a commission credit.
- Commission currency must be EGP and payment, agent-wallet, and actor IDs must
  be non-empty.
- Commission credit must be idempotent and must create the wallet ledger/audit
  records through `IWalletService`.
- Fees and Commissions must not modify wallet tables directly.

The event contract is:

```csharp
public sealed record PaymentCompletedEvent(
    Guid EventId,
    Guid PaymentId,
    string PaymentReference,
    Guid CustomerId,
    Guid? AgentId,
    Guid? AgentWalletId,
    decimal ServiceFee,
    string Currency,
    DateTimeOffset OccurredAt,
    int Version);
```

Payment Processing is the only publisher. The event must be published only
after the payment completion and wallet capture have been committed.

## 6. Fee calculation contract

Fees and Commissions exposes a calculation service to Payment Processing:

```csharp
public interface IFeeCalculator
{
    FeeCalculationResult Calculate(FeeCalculationRequest request);
}
```

The request must contain the biller/service identity, bill amount, calculation
time, and promotion context. The result must contain bill amount, service fee,
total amount, currency, and the rule applied.

The calculation must support fixed, percentage, tiered, and promotional rules
without requiring changes to Payment Processing. Promotion eligibility is
resolved by the server from configured biller identity and UTC time; callers do
not send a trusted promotion boolean.

The current request shape is:

```csharp
public sealed record FeeCalculationRequest(
    Guid BillerId,
    string ServiceType,
    decimal BillAmount);
```

`ServiceType` is the current fee-rule key. `ServiceId` is intentionally not
accepted until the Biller Catalog supplies a stable service identity and a
service-ID-based rule mapping.

The current result type is `FeeCalculationResponse`. Fee values are loaded from
the `Fees` configuration section and calculations use the shared
`AwayFromZero` rounding policy.

## 7. Payment events

Payment Processing publishes events after a state change has been committed.
The initial event names are:

```text
PaymentFundsHeld
PaymentSentToBiller
PaymentCompleted
PaymentFailed
PaymentUnknown
PaymentRefunded
PaymentRejected
```

The common event envelope is:

```csharp
public sealed record PaymentEvent(
    Guid EventId,
    string EventType,
    PaymentSummary Payment,
    string? Reason,
    int Version);
```

Event requirements:

- `EventId` is unique.
- Events contain no passwords, tokens, or card details.
- Consumers must tolerate duplicate delivery.
- Handlers must be idempotent.
- Events are published only after the relevant payment and wallet transaction
  has succeeded.
- Handler failures must be logged and retried without changing the payment
  result.

## 8. Notification contract

Notifications consumes payment events through the messaging contract. A
notification contains:

```csharp
public sealed record NotificationMessage(
    Guid NotificationId,
    Guid PaymentId,
    Guid CustomerId,
    string Channel,
    string TemplateName,
    IReadOnlyDictionary<string, string> TemplateData,
    DateTimeOffset CreatedAt);
```

Supported channels:

```text
SMS, Push, Email
```

Supported templates initially include:

```text
PaymentCompleted
PaymentFailed
PaymentUnknown
PaymentRefunded
```

Notification delivery must not fail or roll back a payment. A failed message is
retried three times and then marked `Undelivered`.

## 9. Messaging boundary

The first implementation may use an in-process event bus. The public boundary
must remain an event publisher/subscriber contract so the implementation can be
evolved to a broker or separate service later.

```csharp
public interface IEventBus
{
    Task PublishAsync<TEvent>(
        TEvent eventMessage,
        CancellationToken cancellationToken = default);
}
```

Member 2 publishes payment events. Member 4 owns notification and commission
consumers. Reconciliation consumes the agreed payment and settlement data.

The current code provides `InProcessEventBus` as the first implementation and
registers `PaymentCompletedCommissionHandler` as the commission consumer.
Payment Processing should inject `IEventBus` and publish
`PaymentCompletedEvent` only after its payment and wallet-capture transaction
has committed. The consumer does not receive or trust a caller-supplied actor;
the commission service resolves the configured system actor internally.

## 10. Database and migration conventions

- PostgreSQL 16 is the shared database.
- EF Core migrations are stored in the repository.
- Monetary columns use `numeric(18,2)`.
- Timestamps use UTC `DateTimeOffset` values.
- Feature owners own migrations for their tables.
- A migration must not modify another feature's tables without review from that
  feature owner.
- Financial records are append-only; ledger and audit records are never deleted.

## 11. Integration decisions to confirm with the team

- The internal service actor used for commission credit.
- How Payment Processing supplies `agentWalletId`.
- The final fee-income accounting representation.
- The first event-bus implementation and retry storage.
- The final payment entity and wallet-hold foreign-key arrangement.

These decisions must be recorded here before the dependent implementation is
merged.

## 12. Commission system actor decision

- Automated commission operations use a dedicated `StaffUser` with
  `StaffRole.Support` because the current authorization model has no `System`
  role.
- The actor is provisioned idempotently during application bootstrap.
- Its identity is configured through `PayLink:Commission:SystemActorId`.
- The configured actor name is `PayLink Commission Service`.
- Commission processing must load this configured actor and must not trust an
  arbitrary caller-supplied actor ID.
