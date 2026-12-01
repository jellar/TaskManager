# ADR-0003: Regional stamps for EU/UK data residency

- Status: Accepted
- Date: 2026-12-01
- Deciders: Product owner
- Related: NFR-01, PRD-12

## Context
Tenants choose EU or UK residency at sign-up; all data, AI processing, indexes and backups must stay there.

## Options considered
1. **One global deployment, region per data store** — complex routing per request, easy to leak.
2. **Identical regional stamps** (West Europe, UK South), each fully self-contained; a thin global
   directory maps tenant → stamp; Front Door routes by tenant host/claim.

## Decision
Option 2. Azure OpenAI uses **regional Standard** deployments (not Global) in each stamp. The global
tenant directory holds only tenant ID, name, region and routing data.

## Consequences
- Infra is parameterised by region; deploy pipeline takes `region` as input.
- UK South model availability/quota must be verified (PRD-08 open question).
