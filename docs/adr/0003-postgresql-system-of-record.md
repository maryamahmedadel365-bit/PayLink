# ADR-0003: Use PostgreSQL as the system of record

- Status: Accepted
- Date: 2026-12-18

## Context

PayLink must preserve wallet balances, holds, ledger entries, payment state,
idempotency keys, outbox messages and audit records. These operations need
transactions, unique constraints and row-level locking. The same model must be
available for local Docker deployment and integration tests.

## Options considered

1. **PostgreSQL with EF Core migrations (chosen).** Keep authoritative domain
   state in PostgreSQL and use EF Core for mapping, migrations and transactions.
2. **Document database.** Store payment aggregates as documents and coordinate
   wallet and reporting consistency in application code.
3. **In-memory or file-backed persistence.** Use an embedded store for local
   simplicity and replace it for deployment.

## Decision

PostgreSQL 16 is the system of record for all monetary and workflow state.
`PayLinkDbContext` owns the schema mapping and migrations. Unique indexes,
foreign keys, database transactions and wallet row locks enforce invariants;
the in-memory EF provider is used only for isolated unit tests.

## Consequences

- Local development requires Docker or another PostgreSQL 16 instance.
- Schema changes are explicit, reviewable migrations and must be applied before
  new runtime code is deployed.
- Reporting can use database-side filtering and grouping over durable records.
- A future scale-out deployment must preserve the database constraints and
  connection-pool/transaction settings.
