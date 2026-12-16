# Yasmin Mohamed — PayLink prompt-log contribution

| Task | Prompt | Review decision |
|---|---|---|
| Payment state | (prompt1) | Kept enum persistence and stateless state objects; rejected polymorphic EF persistence as unnecessary. |
| Idempotency | (prompt2) | Moved the unique idempotency claim before wallet reserve and biller invocation; a duplicate key with a different request hash is rejected. |
| Fraud checks | (prompt3) | Kept each rule independent and made the first failure return a clear reason. |
| Unknown recovery | (prompt4) | Kept funds held and explicitly rejected automatic refund on timeout or exhausted retries. |
| Reconciliation | (prompt5) | Kept file parsing outside Person 2; this service consumes Person 3's normalized DTO. |
| Integration seams | (prompt6) | Added explicit interfaces and fail-fast defaults; these defaults must be replaced during integration. |

The complete prompts referenced in the table are provided below, after the table. These are structured reconstructions, not verbatim historical prompts.

## Prompt-1

**Context:** PayLink, a bill-payment and digital-wallet backend implemented in C#/.NET. The payment entity currently persists a `PaymentStatus` enum, and its legal lifecycle transitions are defined by the existing Phase 1 state diagram.

**Task:** Refactor payment lifecycle transition validation using the State Design Pattern so that only transitions allowed by the existing payment lifecycle are accepted and illegal transitions are rejected.

**Participants:** `Payment`, `IPaymentState`, concrete payment-state classes, `PaymentStateFactory`, and `PaymentOrchestrator`.

**Input:**

[STATE DIAGRAM]


Constraints:
1. Preserve exactly the legal transitions shown in the supplied state diagram.
2. `Unknown` must not transition directly to `Refunded`; it must first be resolved by a confirmed biller result or reconciliation result.
3. Create an `IPaymentState` interface and a concrete state class for each payment status.
4. Use a `PaymentStateFactory` to obtain the state corresponding to the persisted enum.
5. Keep EF persistence straightforward; do not persist a polymorphic state-object graph.
6. Preserve the existing `Payment.TransitionTo()` behavior: reject illegal transitions, update status, update the failure reason when a non-empty reason is supplied, update `UpdatedAt`, and return the previous status.
7. Do not change the `PaymentStatus` enum or unrelated payment behavior.
8. Use the existing PayLink namespaces and folder structure.

Output: Complete code for every new or modified file, with file paths, followed by a short explanation of the design and any limitations.

---

## Prompt-2

**Context:** PayLink accepts payment requests from customers and agents. Clients may retry a request because of network failures or uncertain responses. A retry must not create a second payment, reserve funds twice, or invoke the biller twice.

**Task:** Design and implement idempotent payment-request handling using an idempotency key and a request fingerprint.

**Participants:** Customer or Agent, `PaymentOrchestrator`, `IdempotencyService`, `IdempotencyRecord`, `Payment`, and Wallet service.

**Input:**

[CLASS DIAGRAM / DOMAIN MODEL]


**Constraints:**
1. The same idempotency key and same normalized request must replay the original response.
2. The same key with a different request fingerprint must be rejected as a conflict.
3. Claim the unique idempotency key atomically before wallet reservation and before calling the biller.
4. Handle concurrent requests safely; do not rely only on an in-memory lookup.
5. Do not reserve funds, create a second payment, or invoke the biller again for a duplicate request.
6. Persist enough response data to replay the original result.
7. Explain the database uniqueness/concurrency protection and failure behavior.

**Output:** Explain the request flow, provide the required interfaces/entities/service changes, and include tests for same-key replay, different-payload conflict, and concurrent duplicate requests.

---

## Prompt-3

**Context:** PayLink must validate a payment before reserving wallet funds. Fraud eligibility consists of independent checks that may evolve separately.

**Task:** Refactor fraud validation into an ordered Chain of Responsibility.

**Participants:** `PaymentOrchestrator`, `FraudCheckService`, `FraudContext`, `AbstractFraudRule`, `BlockedAccountRule`, `AmountLimitRule`, `DailyLimitRule`, and `VelocityRule`.

**Input:**

[REQUIREMENTS]

[CLASS DIAGRAM]

**Constraints:**
1. Implement each check as an independent rule.
2. Preserve a deterministic rule order.
3. Stop at the first denial and return a useful reason.
4. Check existing blocked-account status before running the velocity rule.
5. When the velocity threshold is exceeded, block the account for 10 minutes and reject the current payment.
6. Use the configured limits above; do not silently invent different limits.
7. Register the rules through dependency injection and provide unit tests for each rule and the chain.

**Output:** Provide the interfaces, base rule, concrete rules, service registration, and tests.

---

## Prompt-4

**Context:** A PayLink payment can time out after it is sent to a biller. A timeout does not prove that the biller failed to process the payment. The wallet funds must remain held until the outcome is known.

**Task:** Design the recovery workflow for payments in the `Unknown` state, including scheduled status queries.

**Participants:** `PaymentOrchestrator`, `Payment`, `BillerAdapter`, retry scheduler, callback handler, `UnknownPaymentRetry`, Wallet service, and Reconciliation service.

**Input:**

[STATE DIAGRAM]

[REQUIREMENTS]

**Constraints:**
1. Model retries as scheduled work; do not block the original payment request while waiting.
2. Keep the payment in `Unknown` while the biller outcome remains inconclusive.
3. A confirmed biller success moves `Unknown` to `Completed` and captures the hold.
4. A confirmed refusal moves `Unknown` to `Failed`; only then may the failed-payment refund workflow release the hold.
5. Never release the hold solely because a timeout occurred or retries were exhausted.
6. Make retry execution safe against duplicate callbacks and duplicate retry results.
7. Record attempts, next-attempt time, and exhaustion state.
8. Include tests for timeout, each retry, late confirmation, late refusal, duplicate result, and exhausted retries.

**Output:** Provide the recovery design, implementation, and tests. Show the state transitions and wallet effects for each outcome.

---

## Prompt-5

**Context:** PayLink must compare its payment records with settlement data received from billers. Settlement file parsing and normalization belong to the biller-integration workstream; this reconciliation component consumes normalized records.

**Task:** Implement reconciliation matching between PayLink payments and normalized settlement records, then report discrepancies for review.

**Participants:** `ReconciliationService`, PayLink `Payment` records, normalized `SettlementRecord` DTOs from Person 3, `ReconciliationReport`, and `ReconciliationDifference`.

**Input:**

[NORMALIZED SETTLEMENT DTO]

[CLASS DIAGRAM]

**Constraints:**
1. Match using stable biller/payment references; document the matching key and fallback behavior.
2. Detect records missing from either side.
3. Detect status mismatches and amount mismatches.
4. Do not silently change a payment's status or release wallet funds as a side effect of merely generating a report.
5. Persist the report and its differences so they can be reviewed and audited.
6. Make repeated reconciliation runs safe and traceable.
7. Keep parsing/normalization outside this service; consume the normalized DTO contract from Person 3.
8. Include tests for exact matches and each discrepancy type.

**Output:** Provide the service contract, matching algorithm, persistence model usage, and tests.

---

## Prompt-6

**Context:** PayLink is developed by four members in parallel. Person 2 owns payment workflow, idempotency, fraud, refund, and reconciliation matching. Person 3 owns biller adapters, callbacks, and settlement ingestion. Person 1 owns wallet/ledger/holds. Person 4 owns fees, commissions, notifications, and CI/deployment integration.

**Task:** Define stable interfaces for Person 2's module to communicate with the other modules without depending on unfinished concrete implementations.

**Participants:** Person 1 (Wallet/Ledger/Holds), Person 2 (Payment workflow), Person 3 (Biller integration/Callbacks/Settlement ingestion), and Person 4 (Fees/Commissions/Notifications/CI).

**Input:**

[MODULE OWNERSHIP AND BOUNDARIES]

**Constraints:**
1. Depend on interfaces/contracts rather than another member's unfinished concrete classes.
2. Define request/response DTOs and failure behavior explicitly.
3. Avoid circular project/module dependencies.
4. Use fail-fast defaults for integrations that are not yet configured; do not silently report success.
5. Mark temporary defaults clearly and replace them during integration.
6. Keep ownership boundaries clear: wallet ledger mutations belong to Person 1; biller protocol and settlement parsing belong to Person 3; fee/notification implementations belong to Person 4.
7. Provide contract tests or integration tests that verify the seams.

**Output:** Provide the interfaces, DTOs, dependency-injection registrations, temporary defaults, and an integration checklist.
