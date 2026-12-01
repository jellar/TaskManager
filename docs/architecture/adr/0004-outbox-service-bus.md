# ADR-0004: Transactional outbox + Service Bus for domain events

- Status: Accepted
- Date: 2026-12-01
- Deciders: Product owner
- Related: PRD-07, PRD-11

## Context
Search indexing, notifications, real-time updates and audit consumers must react reliably to changes.

## Options considered
1. **Publish directly after SaveChanges** — lost events on crash.
2. **Transactional outbox table + Worker publishing to Service Bus** — reliable, at-least-once.
3. **SQL change tracking / CDC** — less code, harder to shape events and test.

## Decision
Option 2. `OutboxMessage` written in the same transaction; Worker polls (or uses SQL triggers later),
publishes to Service Bus topics; consumers are idempotent (message ID dedupe).

## Consequences
- Consumers must be idempotent. Index freshness target ≤ 60 s is achievable.
