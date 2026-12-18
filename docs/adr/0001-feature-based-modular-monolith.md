# ADR-0001: Use a feature-based modular monolith

- Status: Accepted
- Date: 2026-12-18

## Context

PayLink has closely related wallet, payment, biller, notification,
reconciliation and reporting workflows. The project needs clear ownership and
independent extension points, but it is delivered as one student project and
must remain easy to run locally with Docker Compose.

## Options considered

1. **Feature-based modular monolith (chosen).** Keep one ASP.NET Core process,
   organize code under feature boundaries, and expose explicit contracts at
   cross-feature seams.
2. **Separate service per feature.** Deploy wallet, payments, billers and
   notifications independently with network APIs or a broker between them.
3. **Layer-first monolith.** Organize all controllers, services and repositories
   by technical layer across the whole application.

## Decision

Use a feature-based modular monolith. The API remains one deployable unit, but
feature directories own their models, services, controllers and contracts.
Provider-specific code stays under `Integrations/`, while shared persistence
is composed in `PayLinkDbContext`. Dependency injection is the composition
boundary; feature code communicates through interfaces or approved event
contracts rather than provider DTOs.

## Consequences

- Local setup, migrations and end-to-end tests remain simple.
- A new biller can be added behind the common adapter contract without changing
  payment orchestration.
- Module boundaries are reviewable in one repository, but runtime scaling is
  at the application level rather than per feature.
- If a feature later needs independent scaling, its contract and durable event
  boundary provide an extraction seam.
