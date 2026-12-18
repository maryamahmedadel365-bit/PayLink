# Person 2 integration contract

## Person 1 — Accounts & Wallet

Consumed contracts:

- `IAccountService.GetAccountAsync(customerId)` provides account type, wallet ID, verification level and block status.
- `IWalletService.ReserveAsync(walletId, total, paymentId, actorId)` reserves the exact amount.
- `CaptureAsync(paymentId, actorId)` is called only after a confirmed success.
- `ReleaseAsync(paymentId, actorId)` is called only after a confirmed refusal.

The payment service never changes wallet balances or ledger entries directly. `actorId` must be a real account. Do not call `ReleaseAsync` for Unknown.

## Person 3 — Biller Catalog / Adapters

Person 2 defines the stable adapter seam:

```csharp
public interface IBillerAdapter
{
    Task<BillerPaymentResult> PayAsync(BillerPaymentCommand command, CancellationToken cancellationToken);
    Task<BillerPaymentResult> QueryStatusAsync(string paymentReference, CancellationToken cancellationToken);
}
public interface IBillerAdapterFactory
{
    IBillerAdapter GetAdapter(string billerCode);
}
```

Map the biller response into `Confirmed`, `Refused`, `Accepted` or `Timeout`. A transport timeout/ambiguous response must not be mapped to Refused. Person 3 owns biller protocol details and callback de-duplication. After validating/de-duplicating a callback, call `PaymentOrchestrator.HandleCallbackAsync(paymentReference, result, serviceActorId, cancellationToken)`; duplicate final callbacks are no-ops because final states have no outgoing transitions. Settlement ingestion should provide `SettlementRecordDto(PaymentReference, BillerReference, Amount, Status) — `Amount` is the bill amount sent to the biller (not the wallet total including PayLink fee).`.

## Person 4 — Fees / Notifications / Eventing

Person 2 consumes:

```csharp
Task<decimal> CalculateAsync(Guid serviceId, string billerCode, decimal amount,
    DateTime at, CancellationToken cancellationToken);
```

The fee result must be exact decimal EGP with two decimal places. Person 4 should replace the temporary `UnconfiguredFeeCalculator` registration.

Payment events are published through `IPaymentEventPublisher`. Replace `LoggingPaymentEventPublisher` with the agreed event-bus publisher and preserve non-blocking notification behavior.

## Shared decisions still required

1. Agree the dedicated service actor ID for scheduled/automated reconciliation.
2. Confirm exact status vocabulary emitted by each biller settlement file; the reconciliation normalizer currently recognizes SUCCESS/PAID/CONFIRMED/COMPLETED, FAILED/REFUSED/DECLINED and PENDING/UNKNOWN/PROCESSING.
3. Merge the real Person 3 adapter factory and Person 4 fee calculator into `Program.cs`; remove the fail-fast defaults.
4. Update the EF Core model snapshot using `dotnet ef migrations add` / `dotnet ef migrations has-pending-model-changes` on a .NET 10 SDK machine after merging the complete team model.
5. Agree whether reconciliation should run as a scheduled event-driven worker (Person 4 architecture evolution) or an authenticated support-triggered job in the interim.


## Recovery and deployment note

Payment idempotency is claimed before the wallet call. If a request is retried after a process interruption, the orchestrator resumes `Initiated` / `FundsHeld` using Person 1's idempotent `ReserveAsync`; if the payment had already reached `SentToBiller`, it queries the biller status instead of issuing another payment command. An in-process semaphore serializes these steps for the current single-instance API. If the team runs multiple API replicas, replace it with a database/distributed lease before deployment; an in-memory lock is not cross-process coordination.
