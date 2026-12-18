# PayLink project review and fixes

This review compares the current Phase 2 implementation with `docs/requirements.md`, the diagrams in `docs/design/`, and the integration handoff documents.

## Fixes applied in this revision

1. **Biller adapter composition:** the API previously registered `UnconfiguredBillerAdapterFactory` even though concrete ElectroCo, AquaCo and TopUpNet adapters and `BillerAdapterFactory` existed. The API now registers the typed HTTP clients, options, mapper and real factory.
2. **TopUpNet callbacks:** callbacks previously reached `LoggingTopUpNetCallbackSink`, which always returned `false`. They now route through `PaymentOrchestrator`, lock the payment against concurrent processing, and apply success/failure through the existing payment state machine. Duplicate/stale callbacks do not capture or release funds twice.
3. **Docker and solution integration:** the mock-biller service is now part of `docker-compose.yml` and `PayLink.sln`, and the API waits for it to start. Local biller URLs and the ElectroCo mock signing secret are configured consistently.
4. **Development HTTP:** the Compose API is explicitly configured for Development and Swagger. HTTPS redirection is skipped in Development so the documented `http://localhost:8080` workflow remains usable.
5. **Local-only controller filter:** the `LocalDemo` action filter required loopback HTTPS, which conflicted with the HTTP-only Compose setup and caused API routes to return 404. It was removed from the account, wallet, payment, reconciliation and fee controllers; those endpoints still use their authentication/authorization policies.
6. **Daily limit calculation:** the rule previously counted Failed and Refunded payments. It now follows AMB-3 in the requirements and counts only Completed, FundsHeld, SentToBiller and Unknown payments.
7. **Registration uniqueness:** customer and agent registration now reject duplicate phone numbers as well as duplicate email addresses; the database enforces a unique phone index and an account test covers the duplicate case.
8. **Schema migration coverage:** the model had Biller Catalog, TopUpNet callback receipt and settlement-file entities, but none of those tables existed in the migration history. Added a migration for all six missing tables and updated the EF model snapshot.
9. **Local biller catalog:** a fresh Development database now seeds ElectroCo, AquaCo and TopUpNet services with required account-reference fields. Payment orchestration validates the selected service, biller, active status, amount range and required reference before creating a payment.
10. **README:** corrected the project status and added the local mock-biller workflow.
11. **Biller catalog API integration:** registered the concrete catalog service alongside its shared interface and excluded EF back-references from JSON output so the public catalog endpoint resolves and serializes correctly.

## Issues still requiring implementation or a team decision

| Priority | Requirement / area | Finding | Why it remains open |
|---|---|---|---|
| High | FR-8 / US-D3 bill inquiry | No bill-inquiry endpoint or biller inquiry contract exists. | Each biller needs an inquiry contract and mock response format; payment requests currently accept a biller account reference and amount directly. Do not invent a bill amount. |
| High | FR-14 / US-B10 callback security | The callback receipt is deduplicated, but the callback endpoint has no provider signature/secret validation. | A shared callback authentication contract and secret rotation policy are needed before production. |
| High | FR-10 / NFR-1 distributed idempotency | Payment locks are in-process only. | The code comment already notes that multi-instance deployments need a database/distributed lease. A DB-level claim/lease and concurrency integration tests are required for horizontal scale. |
| High | FR-11 / FR-12 transactional workflow | Payment status, wallet finalization and event publication span separate commits. | A crash after wallet capture but before event publication can lose commission/notification events. A transactional outbox is required. |
| Medium | FR-15 | NetCo daily batch adapter is not implemented. | Requirements AMB-11 explicitly marks NetCo optional; only ElectroCo, AquaCo and TopUpNet are mandatory. |
| Medium | FR-18 / AMB-3 | Daily-limit reads and payment creation are not serialized as one operation. | Concurrent requests can both pass the limit check. This needs a database-level per-customer lock/serializable transaction and concurrency tests. |
| Medium | FR-24 | Fee and fraud settings are read from configuration at startup. | There is no persisted admin-editable configuration endpoint or audit trail for runtime edits. |
| Medium | FR-23 | Notification attempts occur inline, with retries in the same request/event handler. | There is no durable background retry worker for notifications after process restart. |
| Medium | FR-25 | Wallet money movements create audit records, but there is no general audit coverage test proving every ledger movement has exactly one audit record. | Needs a cross-module audit invariant and integration tests. |
| Medium | FR-27 | Completed-payment customer refund request/approval workflow is not implemented. | The current `RefundService` is for releasing failed-payment holds; FR-27 is a distinct pending/approved/rejected workflow and must not change Payment from Completed. |
| Medium | FR-28 | Daily aggregate reporting endpoint is not implemented. | Requires date-range and biller grouping semantics. |
| High | FR-8 / US-D3 bill inquiry | No bill-inquiry endpoint or biller inquiry contract exists. | The local catalog and required account-reference validation are now wired into payment initiation, but the system still accepts the amount from the payment request rather than obtaining it from a biller inquiry. |
| Medium | FR-4 | Card top-up is represented as a source enum; there is no simulated card authorization/decline provider. | A fake card processor contract and explicit success/decline test cases are needed. |
| Medium | AMB-12 | Agent payments currently hold funds from the customer's wallet, while the requirements list this as an open team decision. | Confirm with the TA whether the agent wallet or customer wallet is charged before changing behavior. |
| Low | NFR-2 / NFR-6 | The measured domain baseline is 75.63% (1,676/2,216 unique lines) under the documented scope, and CI now enforces the 70% minimum. No load-test project exists. | Keep coverage above 70% and add performance tests before claiming all NFR targets are met. |

## Verification status

The source was statically inspected and updated. The current workspace has now
verified the Release build, the PostgreSQL migrations, the standard Compose
startup, both health endpoints, and the full PostgreSQL-backed test suite
(139 passed, 0 failed). Live API smoke checks and host-level API integration
tests also verified health, Swagger,
the public biller catalog and anonymous authorization responses. Coverage
threshold enforcement is now configured;
load testing and the remaining
functional gaps listed above still require completion before treating the
project as release-ready.
