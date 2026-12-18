# Payment Workflow, Fraud & Reconciliation — Person 2

## Scope delivered

This feature slice implements the Person 2 allocation in `PayLink_Phase2_Fair_Work_Distribution_with_Dependencies.pdf`:

- Payment orchestration and the legal lifecycle: Initiated, FundsHeld, SentToBiller, Completed, Failed, Unknown, Rejected and Refunded.
- Unique idempotency keys, request fingerprints and replay of the original payment outcome.
- Fraud checks for account status, single-payment limits, daily limits and velocity blocking.
- Safe failed-payment handling: release the wallet hold only after a confirmed biller refusal; Unknown remains held.
- Unknown-payment re-query scheduling at 1, 5 and 15 minutes, up to three attempts.
- Payment reference lookup and ordered transition history.
- Reconciliation matching scoped to a single dated settlement batch, discrepancy reporting and settlement-based resolution of Unknown payments.

## Architecture

Feature code lives in `src/PayLink.Api/Features/Payments/`:

- `Models/` — Payment, transitions, idempotency, refunds, retry state and reconciliation records.
- `States/` — State pattern for the legal payment transitions.
- `Fraud/` — ordered Chain of Responsibility rules.
- `Contracts/` — stable fee and biller integration contracts.
- `Services/` — PaymentOrchestrator, RefundService, ReconciliationService and the Unknown-payment retry worker.
- `Controllers/` — authenticated payment and reconciliation endpoints.

The module consumes Person 1's `IAccountService` and `IWalletService`. It does not duplicate wallet ledger logic. It consumes `IFeeCalculator` from Person 4 and `IBillerAdapterFactory` from Person 3 through explicit contracts.

## Local endpoints

All endpoints follow Person 1's `[LocalDemo]` safeguard and require authentication.

| Method | Route | Purpose |
|---|---|---|
| POST | `/api/payments` | Submit a bill payment; requires `IdempotencyKey` |
| GET | `/api/payments/{reference}` | Support/Admin payment lookup |
| GET | `/api/payments/{paymentId}/history` | Support/Admin transition trail |
| POST | `/api/payments/{paymentId}/query-unknown` | Support/Admin manually trigger a due Unknown query |
| POST | `/api/reconciliation/run` | Support/Admin reconcile normalized settlement records |
| GET | `/api/reconciliation/{reportId}/differences` | Read report discrepancies |

## Integration status and boundaries

Person 3 must implement `IBillerAdapterFactory` / `IBillerAdapter` and pass normalized settlement rows as `SettlementRecordDto`. Person 4 must implement `IFeeCalculator` and connect the `IPaymentEventPublisher` contract to the agreed event bus. Temporary fail-fast implementations are registered so the API composition root can start before those modules are merged; they deliberately do not simulate successful biller or fee behavior.

The wallet contract requires a real, existing account ID as `actorId`. A customer may pay for their own wallet; an authenticated agent may pay on behalf of a customer when `AgentId` matches the authenticated agent. Automated settlement execution should use an agreed service actor rather than a fabricated ID.

## Database

`20261214100000_AddPaymentsAndReconciliation` adds payment, idempotency, transition, refund, Unknown retry, normalized settlement, report and difference tables. Monetary columns use PostgreSQL `numeric(18,2)`. Idempotency keys, payment references and Unknown retry payment IDs have unique indexes.

## Important safety behavior

- A duplicate key with the same request fingerprint returns the existing payment; a key reused with different request data is rejected.
- The idempotency key is claimed in the database before reserving funds or calling a biller. A per-payment in-process semaphore prevents duplicate API requests from issuing the same biller command concurrently; a repeated request can resume an Initiated/FundsHeld payment idempotently, and a SentToBiller payment is queried rather than submitted again.
- A biller timeout or ambiguous network result moves the payment to Unknown; funds remain held.
- Unknown is not refundable by timeout, retry exhaustion or missing settlement data.
- Only a confirmed refusal can move SentToBiller/Unknown to Failed, then after wallet release to Refunded.
- A confirmed settlement can resolve Unknown to Completed or Failed/Refunded.
- Reconciliation flags missing records, status mismatches and bill amount mismatches (the biller settles the bill amount, not PayLink's wallet total); it does not silently overwrite already-final payment outcomes.

## Refund boundary

The implemented refund path is the failed-payment path: after a confirmed biller refusal, release the active hold and then mark the payment Refunded. A timeout or unresolved Unknown payment is never refunded.

The separate Phase 1 FR-27 request/approval flow for a *completed* payment is not implemented here. Person 1's current wallet contract has no captured-funds reversal/debit primitive, and its handoff explicitly requires a team decision before adding a post-completion refund. Crediting a wallet without a corresponding reversal/accounting event would be unsafe. The team must agree on that wallet contract before implementing FR-27.

## Test evidence

Person 2 tests are in `tests/PayLink.Tests/Payments/`:

- legal lifecycle and illegal transitions;
- duplicate idempotency request;
- timeout to Unknown with no release/capture;
- confirmed refusal with release and refund record;
- settlement status discrepancy.

**Execution status:** tests were authored but could not be executed in this environment because the .NET SDK is not installed. Run `dotnet restore PayLink.sln` and `dotnet test PayLink.sln` on a .NET 10 machine before merge. Record actual results; do not treat authored tests as passing evidence.
