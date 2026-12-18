# PayLink Phase 2 Gap Matrix

This document is the working checklist for completing the whole project. It was
created from the student brief, the Phase 2 work-distribution document, the
current repository, `docs/review-and-fixes.md`, and the team coordination notes.

It is a status matrix, not a replacement for the requirements or the final
report. A feature marked **Implemented - verify** exists in the repository but
still needs the relevant automated test, integration check, or evidence before
it can be claimed as complete.

## Status legend

- **Implemented - verify:** code exists; verification or evidence is still required.
- **Open - implement:** the requirement is missing or incomplete.
- **Decision required:** implementation depends on an agreed team or TA decision.
- **Deferred:** explicitly optional in the brief.
- **Submission evidence:** documentation, history, or final-deliverable work.

## Current repository baseline

| Area | Current state | Owner for follow-up |
| --- | --- | --- |
| Worktree | Clean on `main`, tracking `origin/main`. | Member 4 |
| Tags | `phase-1` exists; `final` does not yet exist. | Member 4 |
| Technology | ASP.NET Core/.NET 10, PostgreSQL 16, EF Core migrations, Docker Compose, GitHub Actions and xUnit are present. | Member 4 |
| Accounts and Wallet | Registration, verification, account status, ledger-backed wallets, holds, top-ups, refunds for failed payments and commission credit are implemented. | Member 1 |
| Biller Catalog | Catalog, services, input fields, validation and development seeding are implemented. | Member 3 |
| Payment Processing | Lifecycle, basic idempotency, fraud rules, timeout handling, unknown-payment retry and callback integration are implemented. | Member 2 |
| Biller Integration | ElectroCo, AquaCo and TopUpNet adapters/mock endpoints, ElectroCo v2 mapping and settlement CSV normalization are present. | Member 3 |
| Fees and Commissions | Fixed, percentage, tiered and promotion-aware fee strategies plus agent commission handling are present. | Member 4 |
| Notifications | Persistence, event handlers, templates, channels, deduplication and retry-limit behavior are present. | Member 4 |
| Reconciliation | Settlement ingestion, normalized records, matching and difference reports are present. | Member 2 |
| Local deployment | API, PostgreSQL and mock billers are defined in Compose; full smoke verification is still required. | Member 4 |

## Functional gaps

| Requirement or outcome | Status | Required completion work | Owner |
| --- | --- | --- | --- |
| Bill inquiry before payment (FR-8) | Implemented - verify | Common adapter inquiry contract, ElectroCo/AquaCo/TopUpNet provider implementations, mock responses, persisted five-minute inquiries, inquiry endpoint, and payment binding are implemented. | Member 3 for adapters; Member 2 for payment API |
| Secure TopUpNet callbacks (FR-14) | Implemented - verify | HMAC-SHA256 callback authentication, Compose/development secrets, mock signing and tests for invalid, replayed and duplicate callbacks are implemented. | Member 3 |
| Distributed idempotency (FR-10/NFR-1) | Implemented - verify | API idempotency remains database-unique, durable dispatch rows are atomically claimed with a Processing state, and stale claims are recovered. PostgreSQL multi-request evidence remains required. | Member 2 |
| Atomic daily-limit enforcement (FR-18) | Implemented - verify | A final daily-limit check now runs inside the row-locked wallet reservation transaction, including the current payment, so concurrent requests serialize before a hold is created. PostgreSQL concurrency evidence remains required. | Member 2 |
| Transactional payment events (FR-11/FR-12) | Implemented - verify | Completed and refunded payment events are persisted in `PaymentEventOutbox` with the payment transition, dispatched immediately through the existing bus, and retried by a hosted worker after restart or dispatch failure. PostgreSQL restart/replay evidence remains required. | Member 4 with Member 2 |
| Runtime fee and limit editing (FR-24) | Implemented - verify | Added admin GET/PUT runtime settings, validation, live fee/fraud-limit updates and audit records containing old/new values. Settings are process-local until a future configuration store is introduced. | Member 4 |
| Durable notification retry (FR-23) | Implemented - verify | Persisted undelivered notifications now carry a retry schedule/counter and a hosted worker retries them after process restart. Initial delivery still uses three attempts; durable retries add up to three recovery attempts. | Member 4 |
| Audit invariant (FR-25) | Implemented - verify | Add integration evidence that every money movement has exactly one audit record with actor, time and reason. | Member 1 |
| Completed-payment refund request/approval (FR-27) | Implemented - verify | Added a separate pending/approved/rejected refund-request lifecycle, support/admin decision endpoints, and an idempotent compensating wallet refund ledger entry while retaining the payment as `Completed`. | Member 2 |
| Daily aggregate reporting (FR-28) | Implemented - verify | `GET /api/reports/daily-aggregates` is restricted to Admin/Support and accepts a UTC half-open range of at most 31 days. It groups by biller code, counts all payments, sums fees for Completed payments, sums credited commissions, counts final failures (Failed, Rejected and Refunded), and returns per-biller plus overall totals. | Member 2 |
| Simulated card approval/decline (FR-4) | Implemented - verify | Added a deterministic card-authorization contract and simulator: explicit numeric cards ending in 0 decline before any wallet ledger write; omitted card numbers remain approved for local compatibility. | Member 1 |
| Agent wallet source (AMB-12) | Decision required | Confirm with the TA whether the customer or agent wallet is charged, then align payment, wallet and commission behavior. | Member 1 with Member 2 |
| NetCo daily batch | Deferred | Keep the integration boundary extensible; implementation is optional after the three mandatory billers and all required evidence are complete. | Member 3 |

## Quality, technical, and operational gaps

| Requirement | Status | Required completion work | Owner |
| --- | --- | --- | --- |
| Eight mandatory hard cases | Implemented - verified | All eight cases have direct automated evidence. The last clean PostgreSQL-backed suite before the outbox migration passed 151/151 tests; rerun after the current migration. | Relevant feature owner; Member 4 coordinates |
| API and database integration coverage | Implemented - verified | Five `ApiHostIntegrationTests` cover health, Swagger, catalog serialization, anonymous authentication and role restrictions; the current migration chain contains 18 migrations and requires a final PostgreSQL rerun. | Member 2 with Member 1 |
| At least 20 documented REST endpoints | Implemented - verified | The generated Swagger document contains 26 paths and 28 operations, matching the 26 controller operations plus `/` and `/health`. | Member 4 |
| Domain coverage above 70% | Implemented - verified | Current baseline is 75.63% (1,676/2,216 unique lines) using `Features` code excluding Controllers, DTOs, Repositories, Contracts and Interfaces. `scripts/check-domain-coverage.ps1` enforces the same 70% minimum in CI. | Member 4 |
| 100 payments per second for one minute | Implemented - verify | Repeatable evidence is recorded in `docs/performance/load-test-evidence.md`: four 6,000-request runs completed with 0 errors and 96.30-97.65 observed RPS. The high reported p95 (about 58-59 seconds) remains a performance risk to explain and improve if required. | Member 4 |
| Biller outage isolation | Implemented - verify | Provider adapter timeout/refusal tests and the shared workflow are covered; capture the explicit ElectroCo-off/AquaCo-and-TopUpNet-live scenario if the submission requires it. | Member 3 |
| ElectroCo v2 isolation | Implemented - verify | `docs/biller-integration/electroco-v2-change.md` records the isolated mapper/adapter file boundary; attach the final diff proof if required. | Member 3 |
| Local deployment health check | Implemented - verified | Rebuilt the current Compose stack; API and mock-biller health returned HTTP 200, catalog returned three billers, Swagger returned HTTP 200, and PostgreSQL was healthy. Evidence: `docs/deployment/compose-verification.md`. | Member 4 |
| Rollback | Implemented - verify | Execute or demonstrate the documented rollback procedure and preserve evidence. | Member 4 |

### API and database integration evidence

| Check | Evidence | Result |
| --- | --- | --- |
| PostgreSQL schema | Dedicated `paylink_wallet_test` database was updated through the current 18-migration chain; the full PostgreSQL-backed suite then passed 155/155. | Pass |
| API health and documentation | `GET /health` returns 200 and `/swagger/v1/swagger.json` returns 200. | Pass |
| Public catalog endpoint | `GET /api/billers` returns 200 with the three seeded billers. | Pass |
| Bill inquiry and payment binding | `POST /api/payments/inquiries` stores the provider amount/fee for five minutes; authenticated payment requests require a matching inquiry ID. Unit and adapter tests pass; live authenticated Compose call remains optional evidence. | Pass with live-call evidence optional |
| Anonymous authorization | Anonymous payment POST and admin-only biller POST both return 401. | Pass |
| Automated host-level API coverage | Five `ApiHostIntegrationTests` use `WebApplicationFactory` with an isolated in-memory database and test health, Swagger, catalog serialization, anonymous authentication and role restrictions. | Pass |

### Mandatory hard-case evidence

The last clean PostgreSQL-backed test suite was run after resetting the isolated test database: **151 passed, 0 failed, 0 skipped**, before the durable payment-event outbox migration. The evidence map below records the direct automated evidence for every case; rerun the full suite after applying the current migration.

| Required hard case | Evidence | Result | Owner |
| --- | --- | --- | --- |
| Same payment request sent twice | `PaymentOrchestratorTests.DuplicateRequest_ReturnsOriginalPayment_AndCallsBillerOnce` | Pass | Member 2 |
| ElectroCo takes 12 seconds to respond | `BillerAdapterContractTests.ElectroCo_12SecondResponse_IsTimedOutByTheAdapterBudget` uses a provider handler delayed for 12 seconds and verifies cancellation at the configured 10-second adapter budget. | Pass | Member 3 |
| AquaCo refuses with an error code | `BillerAdapterContractTests.AquaCo_SendsXmlAndMapsRefusalCode`; workflow behavior is also covered by `PaymentOrchestratorTests.BillerRefusal_ReleasesHold_AndMarksPaymentRefunded`. | Pass | Member 3 |
| Two payments arrive at the same moment | `WalletServiceTests.ConcurrentPayments_ShouldNotOverspend` | Pass | Member 2 |
| SMS provider is down | `NotificationServiceTests.Payment_completion_survives_sms_outage_and_persists_undelivered_status` | Pass | Member 4 |
| TopUpNet sends the same callback twice | `TopUpNetCallbackControllerTests.SameReferenceAndStatus_IsDispatchedOnlyOnce` and `PaymentOrchestratorTests.TopUpNetCallback_CompletesUnknownPayment_AndDuplicateDoesNotCaptureTwice` | Pass | Member 3 |
| Settlement file lists a PayLink payment as Failed | `ReconciliationServiceTests.SettlementStatusMismatch_IsIncludedInReport` | Pass | Member 2 |
| A new biller can be added without changing core payment logic | `PaymentOrchestratorTests.ConfiguredNewBillerAdapter_CompletesPaymentThroughCommonWorkflow` configures a new adapter code and verifies completion through the shared payment workflow and adapter contract. | Pass | Member 3 |

## Architecture and documentation gaps

| Deliverable | Status | Required completion work | Owner |
| --- | --- | --- | --- |
| Three ADRs | Implemented - verify | Added ADR-0001 for the feature-based modular monolith, ADR-0002 for the durable payment-event outbox, and ADR-0003 for PostgreSQL system-of-record ownership. Each compares alternatives and records consequences. | Member 4 coordinates; all members review |
| Five design-pattern write-ups | Implemented - verify | Added `docs/design-patterns-evidence.md` consolidating Repository, Value Object, Adapter, Factory and Strategy evidence with illustrative before-code, reconstructed prompt/answer, critique and final mapping. | Feature owners; Member 4 coordinates |
| TDD evidence for three features | Prepared - limitation recorded | Added `docs/tdd-evidence.md` with three implementation/green-verification mappings; separate historical red-test commits were not preserved and are explicitly not fabricated. | Member 4 |
| Phase 2 prompt log | Implemented - verify | Existing `docs/prompt-log.md` contains more than five entries and multiple accepted, fixed and rejected suggestions; reconstructed-history limitations are documented. | All members; Member 4 consolidates |
| Shared contracts | Implemented - verify | `docs/contracts/phase2-shared-contracts.md` records wallet, payment-event, biller inquiry, callback, fee and mock-biller seams; team/TA sign-off is still required for any course-specific ambiguity. | Member 4 coordinates |
| Deployment comparison | Implemented - verify | Added a qualitative local-vs-AWS ECS/Fargate-vs-Azure Container Apps comparison covering cost profile, scaling/operations and risks. | Member 4 |
| README | Implemented - verify | Updated the implementation scope and linked the ADR, deployment-comparison and load-test evidence documents. | Member 4 |
| Final report | Implemented - verify | Added `docs/final-report.md` covering architecture, implemented capabilities, tests, CI/CD, deployment, security/reliability and remaining submission actions. Pattern/TDD/prompt evidence still needs final team consolidation. | Member 4 coordinates; all members contribute |
| Demo video | Open - implement | Record an eight-minute demo showing successful payment, failed/refunded payment and pipeline deployment. | Member 4 coordinates; all members review |
| Final tag | Open - implement | After all phase gates pass, create and verify the `final` tag. | Member 4 |

## Validation state

| Check | Current state | Next verification |
| --- | --- | --- |
| .NET SDK | Available and reported as `10.0.405` in the user terminal. | Continue using the pinned project tool/package versions. |
| Docker engine | User terminal successfully ran `docker info` and `hello-world`. | Continue using Docker Desktop with the `docker-users` group enabled. |
| Compose syntax | Standard and local-overlay configurations parse successfully. | Keep both configurations valid after future Compose changes. |
| PostgreSQL integration tests | Dedicated `paylink_wallet_test` database migrated successfully through all 18 migrations; 155 tests passed and 0 failed after the final outbox and reporting changes. | Preserve the isolated database guard for future changes. |
| CI | Workflow runs restore, format, build, migration, tests, coverage collection, scoped threshold enforcement, image build and local deployment. Local format verification passed; the current coverage report is at `TestResults/**/coverage.cobertura.xml`. | Keep the threshold check green after future code changes. |
| Repository state | Documentation and the verified API catalog fixes are present on `ci-coverage-baseline`; no unrelated changes are visible. | Keep each future subtask isolated and reviewed. |

## Decisions that must be recorded before dependent implementation

1. Which wallet pays for an agent-initiated customer payment.
2. Whether fee income is a wallet-ledger entry and which service owns it.
3. The bill-inquiry request/result contract and how inquiry results are bound to payments. **Resolved in code:** persisted five-minute inquiry IDs are required by the API payment path.
4. TopUpNet callback authentication and secret-rotation behavior. **Resolved for local Phase 2:** HMAC-SHA256 with a configured shared secret; rotation remains an operational deployment step.
5. The durable event approach: transactional outbox, broker, or equivalent service split.
6. At-least-once delivery and duplicate-consumer behavior.
7. The final service-category identifiers used by fee calculation.

## Definition of a complete project

The project is complete only when every **Open - implement** item is closed,
every **Implemented - verify** item has test or deployment evidence, all
**Decision required** items are recorded, and the final report, demo, CI run and
`final` tag contain the verified result.
