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

The current `Payment` entity stores `ServiceId`, `WalletId`, `BillerCode`, and
`BillerAccountRef` in addition to the fields represented above. `PaymentSummary`
is the stable cross-module data shape documented for future event payloads; it
is not currently a separate C# type in the repository.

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

Task<CommissionCreditOutcome> CreditCommissionAsync(
    Guid agentWalletId,
    Guid agentId,
    decimal amount,
    Guid paymentId,
    Guid actorId,
    CancellationToken cancellationToken = default);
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

### 5.1 Biller catalog and adapter contracts

Payment Processing validates the selected service through the catalog before it
creates a biller command:

```csharp
public interface IBillerCatalog
{
    Task<CatalogPaymentValidation> ValidatePaymentAsync(
        Guid serviceId,
        decimal amount,
        IReadOnlyDictionary<string, string> customerInputs,
        CancellationToken cancellationToken);
}
```

The validation result contains `IsValid`, a service snapshot, and validation
errors. The snapshot contains the service ID, biller code/name, protocol, and
amount bounds.

The stable provider boundary is:

```csharp
public sealed record BillerPaymentCommand(
    string PaymentReference,
    string AccountReference,
    decimal Amount,
    string Currency);

public sealed record BillerPaymentResult(
    BillerResultStatus Status,
    string? BillerReference = null,
    string? ErrorCode = null,
    string? Message = null);

public interface IBillerAdapter
{
    Task<BillerPaymentResult> PayAsync(
        BillerPaymentCommand command,
        CancellationToken cancellationToken);

    Task<BillerPaymentResult> QueryStatusAsync(
        string paymentReference,
        CancellationToken cancellationToken);
}

public interface IBillerAdapterFactory
{
    IBillerAdapter GetAdapter(string billerCode);
}
```

`BillerPaymentCommand.Amount` is an EGP `decimal`. Provider-specific DTOs,
URLs, signing, and protocol details stay inside each adapter. The shared
`BillerResultStatus` values are `Confirmed`, `Refused`, `Accepted`, and
`Timeout`.

### 5.2 TopUpNet callback contract

The callback boundary is:

```csharp
public sealed record TopUpNetCallback(
    string EventId,
    string TransactionReference,
    string Status,
    string? ProviderReference = null,
    string? ErrorCode = null);

public interface ITopUpNetCallbackSink
{
    Task<bool> HandleAsync(
        TopUpNetCallback callback,
        CancellationToken cancellationToken);
}
```

The controller persists callback receipts and deduplicates provider events;
the sink applies the result only through Payment Processing's state machine.
Provider authentication/signature verification remains a pending production
security decision.

### 5.3 Settlement ingestion contract

Reconciliation exposes normalized settlement records to Payment Processing:

```csharp
public sealed record SettlementImportResult(
    Guid FileId,
    string FileName,
    DateTime ImportedAt,
    int RecordCount);

public interface ISettlementRecordProvider
{
    Task<SettlementImportResult> ImportAsync(
        string fileName,
        TextReader reader,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<SettlementRecord>> GetRecordsAsync(
        Guid fileId,
        CancellationToken cancellationToken);
}
```

Each normalized record contains payment reference, biller code, status, EGP
amount, currency, optional biller reference, and settlement time. Matching and
the reconciliation decision remain owned by Payment Processing.

## 6. Fee calculation contract

Payment Processing consumes a small asynchronous boundary:

```csharp
public interface IFeeCalculator
{
    Task<decimal> CalculateAsync(
        Guid serviceId,
        string billerCode,
        decimal amount,
        DateTime calculationTime,
        CancellationToken cancellationToken);
}
```

Fees and Commissions owns the fee-rule calculation behind that boundary:

```csharp
public interface IFeeCalculator
{
    FeeCalculationResponse Calculate(FeeCalculationRequest request);
}
```

The request must contain the biller/service identity, bill amount, calculation
time, and promotion context. The result must contain bill amount, service fee,
total amount, currency, and the rule applied.

The calculation must support fixed, percentage, tiered, and promotional rules
without requiring changes to Payment Processing. Promotion eligibility is
resolved by the server from configured biller identity and UTC time; callers do
not send a trusted promotion boolean.

The current fee-rule request and result shapes are:

```csharp
public sealed record FeeCalculationRequest(
    Guid BillerId,
    string ServiceType,
    decimal BillAmount);
```

`ServiceType` is the current fee-rule key. `ServiceId` is intentionally not
used as the fee-rule key yet. The current `PaymentFeeCalculatorAdapter` passes
the selected service ID as the request's `BillerId` field and maps the biller
code to a service type (`Electricity`, `Water`, `Mobile`, or `Internet`). This
is a temporary integration bridge; the final service identity decision remains
pending in the decision register.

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

The repository currently publishes these concrete events through `IEventBus`:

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

public sealed record PaymentRefundedEvent(
    Guid EventId,
    Guid PaymentId,
    string PaymentReference,
    Guid CustomerId,
    string Reason,
    DateTimeOffset OccurredAt,
    int Version);
```

`PaymentEvent` in
`PaymentOrchestrator` is a logging-only internal publisher DTO, not the
cross-module event envelope.

Event requirements:

- `EventId` is unique.
- Events contain no passwords, tokens, or card details.
- Consumers must tolerate duplicate delivery.
- Handlers must be idempotent.
- Events are published only after the relevant payment and wallet transaction
  has succeeded.
- Handler failures must be logged and retried without changing the payment
  result. The current in-process bus executes handlers synchronously and does
  not yet provide durable outbox storage or retry persistence; that is an
  implementation gap, not a reason to change the public event boundary.

## 8. Notification contract

Notifications consumes payment events through the messaging contract. The
current persisted delivery shape is:

```csharp
public sealed record NotificationDelivery(
    Guid Id,
    Guid PaymentId,
    Guid RecipientId,
    NotificationChannel Channel,
    string Recipient,
    string Body,
    NotificationStatus Status,
    int Attempts);
```

Supported channels:

```text
Sms, Email, Push
```

Supported templates initially include:

```text
PaymentCompleted
PaymentFailed
PaymentUnknown
PaymentRefunded
```

Notification delivery must not fail or roll back a payment. A failed delivery
is retried three times and then marked `Undelivered`. The current handlers
consume `PaymentCompletedEvent` and `PaymentRefundedEvent`; failed and unknown
notification event handlers remain part of the planned event contract.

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

## 11. Decision register

This register separates the shared baseline from decisions that must not be
silently assumed by dependent implementation. “Recorded baseline” means the
rule is the current project contract. “Pending approval” means the rule must be
confirmed before the affected implementation or diagrams are finalized.

### Recorded baseline

| Decision | Recorded rule | Responsible member |
| --- | --- | --- |
| Money and rounding | Use `decimal`, EGP, `numeric(18,2)`, and `AwayFromZero` rounding at business boundaries. | Member 1 / Member 4 |
| Ledger and audit integrity | Wallet balances are derived from append-only ledger entries; financial and audit records are not deleted or directly overwritten. | Member 1 |
| Payment event timing | Publish payment events only after the relevant payment and wallet state changes have committed. | Member 2 |
| Duplicate event delivery | Consumers must be idempotent and tolerate duplicate delivery. The initial in-process bus remains behind the messaging boundary. | Member 4 |
| Commission eligibility | Commission is calculated from a trusted completed-payment event, only after captured funds, and is credited at most once. A zero-fee promotion creates no commission credit. | Member 4 |
| Commission actor | Automated commission uses the configured `PayLink:Commission:SystemActorId`; callers cannot choose an arbitrary actor. | Member 4 |
| Notification failure | Notification failure must not fail or roll back a payment; retry three times, then mark the message `Undelivered`. | Member 4 |
| Unknown outcomes | Unknown payments remain held and are not automatically refunded. Unknown or conflicting TopUpNet callbacks cause logging/reconciliation handling only; they do not move money automatically. | Member 2 / Member 3 |
| Optional NetCo | NetCo settlement ingestion remains optional after the three required billers. | Member 3 |

### Pending approval

| Decision | Why it is blocking | Required approval |
| --- | --- | --- |
| Agent wallet source (`AMB-12`) | Determines which wallet is reserved and how agent payment diagrams and tests are written. | TA and team |
| Daily-limit counting (`AMB-3`) | Determines whether active holds contribute to the daily aggregate and limit enforcement. | Team, with Member 2 and Member 4 |
| Refund fee and commission behavior (`AMB-5`, `AMB-13`) | Determines the compensating ledger entries and the separate completed-payment refund model. | Team, with Member 1, Member 2 and Member 4 |
| Fee-income accounting | The fee calculation exists, but the destination ledger/account and exactly-once entry semantics are not finalized. | Team, with Member 1 and Member 4 |
| Bill-inquiry contract | The exact request, response, bill identity and amount rules must be shared by Payment Processing and Biller Integration. | Member 2 and Member 3 |
| Callback authentication | Signature format, replay protection, timestamp/nonce rules and secret rotation for biller callbacks are not finalized. | Member 3 and security review |
| Durable event delivery | The outbox/retry persistence strategy and later broker choice are not finalized; the in-process bus alone is not durable. | Member 4 and team |
| Payment/hold relationship | The final payment entity and wallet-hold foreign-key arrangement must be agreed before cross-feature migrations. | Member 1 and Member 2 |
| Service identity key | Whether fee rules and biller contracts use `ServiceType` or a stable `ServiceId` must be settled with the catalog contract. | Member 2 and Member 3 |

Dependent code must not silently choose a pending decision. Until approval is
recorded here, the affected subtask remains blocked or must be implemented only
behind an explicitly temporary configuration/adapter boundary.

## 12. Commission system actor decision

- Automated commission operations use a dedicated `StaffUser` with
  `StaffRole.Support` because the current authorization model has no `System`
  role.
- The actor is provisioned idempotently during application bootstrap.
- Its identity is configured through `PayLink:Commission:SystemActorId`.
- The configured actor name is `PayLink Commission Service`.
- Commission processing must load this configured actor and must not trust an
  arbitrary caller-supplied actor ID.
