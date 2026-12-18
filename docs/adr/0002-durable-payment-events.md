# ADR-0002: Persist payment completion events in an outbox

- Status: Accepted
- Date: 2026-12-18

## Context

Completing a payment must not lose the commission and notification work if the
process stops after the payment state is committed. A purely in-process event
bus is fast, but an event raised only in memory disappears during a restart.

## Options considered

1. **Durable database outbox with immediate dispatch (chosen).** Store the
   completed/refunded event payload and event ID with the payment transition,
   dispatch it immediately through the existing in-process bus, and retry
   pending or failed rows through a hosted worker.
2. **External broker first.** Publish to RabbitMQ or Kafka and let consumers
   process the event independently.
3. **Synchronous handler calls only.** Invoke commission and notification
   services directly after the payment operation and rely on request retries.

## Decision

Use `PaymentEventOutbox` in PostgreSQL. Completed and refunded payment events
are serialized with a stable event ID. Immediate dispatch keeps local behavior
responsive; the worker recovers pending, failed and stale-processing rows after
restart. Consumers retain idempotency protections so a crash between dispatch
and marking the row processed is safe to replay.

## Consequences

- Payment completion events survive API restarts and temporary handler errors.
- The database stores event payloads and requires retention/cleanup policy for
  a future production deployment.
- The current application avoids a new broker dependency, but the outbox
  dispatcher is an extraction seam for a future broker.
- Wallet finalization remains owned by the wallet service; the outbox records
  the payment event after the wallet operation succeeds.
