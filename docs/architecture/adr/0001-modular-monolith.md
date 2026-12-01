# ADR-0001: Modular monolith with vertical slices

- Status: Accepted
- Date: 2026-12-01
- Deciders: Product owner
- Related: PRD-00, PRD-01

## Context
One developer plus AI agents must ship the MVP in 12 weeks. Operational overhead must be minimal, and
AI agents work best when a feature's code is co-located and conventions are uniform.

## Options considered
1. **Microservices** — independent scaling; high ops, contract and deployment overhead for one person.
2. **Layered monolith (controllers/services/repositories)** — familiar; a feature spreads over many folders,
   making agent changes wide and reviews hard.
3. **Modular monolith with vertical slices** — one deployable API + one Worker; each use case in one folder.

## Decision
Option 3. Features live in `src/TaskManager.Api/Features/<Area>/<UseCase>/` with endpoint, request,
handler and validator together. Domain logic in `TaskManager.Domain`.

## Consequences
- Small, local diffs per story; easy for agents and reviewers.
- Modules can be extracted later if scale demands; architecture tests keep boundaries clean.
