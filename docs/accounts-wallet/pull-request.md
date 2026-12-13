# PR draft — Accounts & Wallet (Person 1)

**Title:** Implement Accounts & Wallet module with ledger-backed persistence and concurrency protection

## Summary
- Customer and agent accounts, verification, status and audit records.
- PostgreSQL schema and EF Core migrations; immutable financial ledger and derived available/held balances.
- Atomic top-up, reserve, capture, release and commission credit; duplicate-reference checks and wallet row locking.
- Local HTTPS authenticated API, role/ownership checks and simulated top-ups.
- Money/customer unit tests, PostgreSQL integration tests, and authenticated HTTP smoke script.

## Actual verification (complete before submitting)
- Build: [actual outcome]
- xUnit: [actual passed / failed]
- Concurrent reservation test: [actual outcome]
- HTTP smoke checks: [actual outcome]
- Scoped domain/business line coverage: [actual percentage and report path]
- RED/GREEN/REFACTOR: [actual commit hashes, or state incomplete]

## Integration and review
- Base: `main`; compare: `feature/accounts-wallet`.
- Person 2: confirm wallet contracts, transaction boundaries, payment FK and hard-case workflow.
- Person 4: confirm commission eligibility, fee-income accounting, CI PostgreSQL provisioning and Docker/local demo deployment.
- Local demo mode is not production-ready; review open security and cross-module items in `docs/accounts-wallet/README.md`.
- Require teammate review and green CI before merge. Do not include secrets, test output folders or local compose overrides without agreement.
