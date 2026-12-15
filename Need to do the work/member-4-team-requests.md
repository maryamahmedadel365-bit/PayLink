# Member 4 Coordination Requests

This document lists what Member 4 needs from each team member before the Fees,
Commission, Notifications, Eventing, and Delivery work can be completed safely.

## Current status

Validation completed:

- [x] Full solution build succeeds.
- [x] PostgreSQL test database can be recreated and all migrations apply.
- [x] Full test suite passes: **98 passed, 0 failed**.
- [x] Member 1 wallet-credit contract is implemented and consumed by
  Fees/Commissions.
- [x] Member 2 payment completion event integration is implemented and
  consumed by Commission and Notification handlers.
- [x] Notification persistence, idempotency, retry limit, and `Undelivered`
  state are implemented.
- [x] The design folder was not modified.

The remaining work is mainly team approval of financial ownership, durable
event delivery, biller integration, documentation consistency, and separation
of the mixed working tree before commit/push.

## Actual remaining blockers

1. **Fee-income accounting ownership is still undecided.** Confirm whether
   `FeeIncome` is a wallet-ledger entry, which service writes it, and which
   actor/reference fields are required.
2. **Event durability is not complete.** The current bus is in-process and
   synchronous. The team must approve the outbox/broker direction and retry
   behavior for a failed consumer before production use.
3. **Member 3 biller contracts are not finalized in this working tree.** Stable
   biller/service identifiers and mock-biller Compose details are still needed
   for per-service fee rules and end-to-end integration.
4. **The shared-contract document needs synchronization.** Its older wallet
   signature must match the implemented `CommissionCreditOutcome` contract.
5. **The working tree is mixed.** Staged, unstaged, and untracked changes from
   Members 1, 2, and 4 must be reviewed and separated before a focused commit.

## Member 1 — Accounts and Wallet

### Required from Member 1

1. Confirm the final wallet commission-credit contract:

   ```csharp
   Task<CommissionCreditOutcome> CreditCommissionAsync(
       Guid agentWalletId,
       Guid agentId,
       decimal amount,
       Guid paymentId,
       Guid actorId,
       CancellationToken cancellationToken = default);
   ```

2. Confirm that the wallet service verifies:

   - The payment hold is captured.
   - The wallet belongs to the supplied `agentId`.
   - Duplicate commission credit is not added twice.
   - The result distinguishes `Credited` and `AlreadyCredited`.

3. Confirm the internal commission actor:

   - Account type or role.
   - How it is created in local, test, and deployment environments.
   - How its ID is supplied through configuration.
   - The audit name shown for automated commission operations.

4. Confirm wallet transaction behavior:

   - Whether commission credit can participate in a shared transaction.
   - What happens when the wallet succeeds but a later persistence step fails.
   - Whether the wallet operation is safe to retry.

5. Confirm the fee-income accounting contract:

   - Whether `FeeIncome` is written to the wallet ledger.
   - Which service owns the fee-income ledger entry.
   - The required payment reference and actor fields.

6. Provide or review a PostgreSQL integration test proving:

   - Correct agent receives commission.
   - Wrong agent/wallet pairing is rejected.
   - Duplicate commission creates only one ledger entry.
   - Concurrent commission requests do not double-credit.

### Member 4 dependency

Wallet-credit contract, agent ownership validation, duplicate protection, and
the internal actor are implemented. Fee-income ownership and PostgreSQL
commission-concurrency evidence still require team approval/evidence.

## Member 2 — Payment Processing

### Required from Member 2

1. Confirm the final `PaymentCompletedEvent` publisher contract.

2. Confirm that the event is published only after:

   - Payment status becomes `Completed`.
   - The wallet hold is captured.
   - The payment transaction is committed.

3. Confirm the event fields:

   ```text
   EventId
   PaymentId
   PaymentReference
   CustomerId
   AgentId
   AgentWalletId
   ServiceFee
   Currency
   OccurredAt
   Version
   ```

4. Confirm that `AgentId` and `AgentWalletId` are authoritative and refer to
   the same agent.

5. Confirm the event delivery guarantee:

   - At-least-once delivery or another agreed guarantee.
   - Duplicate events are possible and must be safe.
   - Failed consumers are retried.
   - Events are stored in an outbox or another durable mechanism.

6. Provide the payment event publisher integration point so Member 4 can add:

   - Commission handler.
   - Notification handler.
   - Event-bus registration.

7. Confirm the fee-calculation integration:

   - Payment Processing calls `IFeeCalculator` before the wallet hold.
   - The calculated fee is persisted with the payment.
   - The same persisted service fee is used in `PaymentCompletedEvent`.

8. Confirm the following payment scenarios:

   - Completed payment publishes exactly one logical completion event.
   - Failed payment publishes a failure event but no commission event.
   - Unknown payment does not receive commission.
   - Duplicate completion events are accepted safely.

### Member 4 dependency

The publisher integration and trusted payment data are implemented. Tests cover
completion, capture-before-publish, refused payments, and unknown payments.
Production event durability, consumer retry behavior, and duplicate-delivery
guarantees still require an explicit team decision.

## Member 3 — Biller Catalog and Integration

### Required from Member 3

1. Confirm the final biller/service identity contract:

   - Biller ID.
   - Service ID or service-type key.
   - Service category values.
   - Required input fields.

2. Confirm the service categories used by fee calculation:

   ```text
   Electricity
   Water
   Mobile
   Internet
   ```

3. Confirm whether fee rules will use:

   - A stable `ServiceId`, or
   - A normalized service category.

   Member 4 must not maintain a second incompatible service catalog.

4. Provide the catalog data needed for fee rules:

   - Which services use fixed fees.
   - Which services use percentage fees.
   - Which services use tiered fees.
   - Which billers/promotions are eligible.

5. Confirm biller behavior relevant to notifications:

   - Successful payment result.
   - Failed payment result.
   - Unknown/timeout result.
   - Callback or retry result.

6. Provide mock-biller Compose details:

   - Service names.
   - Container names.
   - Ports.
   - Health-check commands.
   - Required environment variables.

7. Provide integration test contracts for:

   - ElectroCo success.
   - AquaCo refusal.
   - TopUpNet callback.
   - Duplicate callback handling.

### Member 4 dependency

Member 4 needs the stable biller/service identifiers before making fee rules
per-biller or per-service and before completing Compose integration.

## Shared team decisions

All members must review and approve these decisions:

1. Money uses `decimal` and EGP.
2. Money rounding uses `AwayFromZero` at the business boundary.
3. Payment events are published after committed state changes.
4. Event consumers are idempotent.
5. Commission is credited only after completion and captured funds.
6. Notification failure never fails a payment.
7. Notification retry policy is three retries, then `Undelivered`.
8. Fee-income accounting is recorded exactly once.
9. The internal commission actor is configured and auditable.
10. The first event bus and later broker/service evolution are documented in an
    ADR.

## Member 4 implementation order and status

1. [x] Finalize the initial shared contracts and record implementation decisions.
2. [x] Implement the commission state machine, idempotency, and wallet contract.
3. [x] Add the production `PaymentCompletedEvent` commission handler.
4. [x] Implement the in-process event bus.
5. [x] Implement Notifications, templates, channels, retries, and
   `Undelivered`.
6. [x] Add notification failure/retry test coverage.
7. [ ] Decide and implement fee-income accounting after wallet ownership
   approval.
8. [ ] Finalize mock billers and eventing in Docker Compose.
9. [x] Add CI coverage, image build, deployment, health check, and rollback
   workflow changes.
10. [ ] Complete ADRs, pattern notes, prompt log, README, and deployment
    evidence review.
11. [x] Recreate the test database, apply migrations, and run the full suite.
12. [ ] Separate the mixed working tree, review the focused diff, then commit
    and push the feature branch.

## Response format for teammates

Each member should reply with:

```text
Owner:
Decision:
Files/interfaces affected:
Test/evidence:
Blockers:
Expected completion:
```
