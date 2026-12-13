# Accounts & Wallet — Maryam Ahmed handoff

## Scope

ASP.NET Core / EF Core / PostgreSQL 16; feature-based modular monolith. The module owns account/customer/agent operations, verification and account status, wallet balances, top-ups, ledger, holds, audit entries and wallet-credit primitives. Payment lifecycle, fraud rules, biller callbacks, fee computation and deployment remain team responsibilities. This is a simulated-money university project, not a production payment system.

## Public contracts

| Contract | Purpose | Caller |
|---|---|---|
| `IAccountService.GetAccountAsync(accountId)` | Customer status and verification, wallet ID | Payment / fraud |
| `IWalletService.GetBalanceAsync(walletId)` | Available and held balance | Payment |
| `ReserveAsync(walletId, amount, paymentId, actorId)` | True on reservation or identical active retry, false for insufficient funds | Payment |
| `CaptureAsync(paymentId, actorId)` | Finalize a held amount after confirmed success | Payment |
| `ReleaseAsync(paymentId, actorId)` | Restore available funds after confirmed failure only | Payment |
| `CreditCommissionAsync(agentWalletId, amount, paymentId, actorId)` | Credit commission calculated elsewhere, once per payment | Fees / commissions |

`actorId` must be a valid account; for internal automated calls use a dedicated service actor agreed by the team. These internal methods are not public HTTP endpoints. Callers must establish authorization and payment ownership, determine commission recipient/amount, and validate final biller outcome. Do not pass an arbitrary user-supplied actor ID. Never release funds solely on timeout. Duplicate finalizations to the same target state are no-ops; opposite finalization is rejected. Reserve after finalization conflicts; PaymentService owns end-to-end idempotency and original-result replay. A reservation can race with account blocking; agree on the transaction boundary for fraud checks. Cross-module payment foreign keys are deferred until the shared payment entity/schema is merged.

Each wallet mutation owns its transaction and calls SaveChangesAsync; call it in a clean scope without another transaction or unrelated pending EF changes. The payment workflow must address failures between wallet and payment-state commits (recovery/idempotent retry or agreed orchestration), and must not call a biller while holding the wallet lock. Commission requires a captured hold; Person 4 must additionally establish that the payment is completed and the recipient is entitled. The commission method rejects zero; a zero-fee promotion should not call it. Fee-income accounting and post-completion refund requests require a team decision, not an extra credit without a corresponding business event.

## Ledger invariant

| Operation | Available change | Held change |
|---|---:|---:|
| Top-up | +amount | 0 |
| Reserve | -amount | +amount |
| Capture | 0 | -amount |
| Release | +amount | -amount |
| Agent commission | +commission | 0 |

Amounts use decimal, with a numeric(18,2) persistence mapping. No stored mutable balance. Wallet locks use `SELECT ... FOR UPDATE` inside ReadCommitted transactions, followed by balance/state queries. Duplicate-reference checks and unique indexes support idempotency. All writers must use the same lock discipline; cross-wallet commission locks are acquired in a stable order. A different-wallet race on a globally unique top-up/payment reference can raise a unique-constraint error; the API maps it to conflict, and internal callers must handle it without retrying a different reference for the same operation. Do not delete ledger entries or financial records.

## Local API

- POST `/api/accounts/register` (anonymous; name, email, phone, password)
- POST `/api/auth/login` (anonymous; returns an opaque ASP.NET Core bearer token, not JWT)
- POST `/api/accounts/agents` (Admin)
- GET `/api/accounts/{id}` (owner or staff)
- PATCH `/api/accounts/{id}/verify`, `/block`, `/unblock` (Admin or Support)
- GET `/api/wallets/{id}/balance`, `/transactions` (owner or staff)
- POST `/api/wallets/{id}/topup` (authorized Customer/Agent, simulated card or agent cash)

Use `Authorization: Bearer <accessToken>` and HTTPS. Do not accept `X-Actor-Id` as identity. New registration requires a password; pre-existing accounts with null hashes cannot sign in. Local admin bootstrap refuses role escalation or password replacement. The local demo filter requires Development, explicit `PayLink:EnableLocalDemo`, loopback and HTTPS. It intentionally disables these endpoints in the original Docker API runtime; coordinate a safe team demo/deployment solution rather than removing safeguards without review. Tokens are short-lived, local rate limiting is basic, and production identity, revocation, durable key storage, distributed rate limits and real funding verification are outside the scope of this patch.

## Test and review evidence (fill from actual runs)

- `dotnet test PayLink.sln` — expected original + Person 1 suite: 31 tests before other team tests; actual: **[record]**.
- `ConcurrentPayments_ShouldNotOverspend` — expected one successful reservation of 80 from 100, one false, final 20 available / 80 held; actual: **[record]**. This is wallet-level evidence, not the full PaymentService Rejected-state test.
- `scripts/accounts-wallet-smoke.ps1` — expected successful registration/login, 401 without valid token, 403 wrong role/owner, safe top-up/retry, staff actions, and agent cash privacy; actual: **[record]**.
- `scripts/accounts-wallet-coverage.ps1` — scoped line coverage: **[record]**. Team-wide domain coverage is a separate metric.
- TDD RED / GREEN / REFACTOR commit hashes: **[record actual commits, do not invent]**.

## Review before merge

Confirm current migration chain with team; share API and wallet contracts; review both databases; ensure integration-test DB exists in CI; keep passwords and generated outputs out of git. Review registration DTO compatibility, authorization for Payment and Biller routes, automatic actor provisioning, accounting/fee integration, and the full hard-case workflow with Person 2. A teammate must review the PR before merging to protected main.
