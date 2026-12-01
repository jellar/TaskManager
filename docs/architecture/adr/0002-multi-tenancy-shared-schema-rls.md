# ADR-0002: Shared-schema multi-tenancy with row-level security

- Status: Accepted
- Date: 2026-12-01
- Deciders: Product owner
- Related: PRD-02, NFR-05

## Context
Up to ~100 tenants / 5,000 users at MVP. Isolation failures are the top product risk.

## Options considered
1. **Database per tenant** — strongest isolation; costly and complex migrations at 100+ tenants.
2. **Schema per tenant** — middle ground; EF Core support is awkward.
3. **Shared schema + `TenantId` + EF global query filters + Azure SQL RLS** — cheap, simple migrations;
   isolation must be enforced in two layers and tested.

## Decision
Option 3, defence in depth: `ITenantOwned` + EF Core global filters (app layer) **and** SQL RLS security
policy using `SESSION_CONTEXT('TenantId')` set per connection (database layer). Isolation test suite gates CI.

## Consequences
- Every new entity must implement `ITenantOwned` (architecture test).
- Background jobs must set tenant context explicitly.
- Path to move a large tenant to its own database later (elastic pool) is kept open.
