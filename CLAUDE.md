# CLAUDE.md — TaskManager

TaskManager is a multi-tenant SaaS work tracker (JIRA-like) with AI features, built by one developer
with Claude Code as the implementation agent. This file is the agent constitution: read it fully
before any task. Nested `CLAUDE.md` files in `src/`, `web/`, `infra/`, `prompts/` and `tests/` add
area-specific rules.

## Sources of truth (read before acting)

| What | Where |
| --- | --- |
| How we work (AI SDLC stages, gates, roles) | `docs/sdlc/ai-sdlc.md` |
| Definition of Ready / Done | `docs/sdlc/definition-of-done.md` |
| Product requirements (one PRD per feature area) | `docs/prd/PRD-*.md`, index in `docs/prd/README.md` |
| Stories planned from a PRD | `docs/backlog/PRD-XX.md` (mirrored as GitHub Issues) |
| Feature designs | `docs/design/PRD-XX-design.md` |
| Architecture and decisions | `docs/architecture/architecture.md`, `docs/architecture/adr/` |
| Templates | `docs/templates/` |
| GitHub calls (PRs, issues, labels) — REST only | `docs/sdlc/github-rest.md` |

If code and docs disagree, stop and flag it. Do not silently pick one.

## The AI SDLC in one screen

```
PRD (human-approved) ─▶ /plan-prd ─▶ backlog + issues ─▶ /design ─▶ design note (+ADR)
   ─▶ /implement-story S-XX-NN ─▶ /verify ─▶ PR (CI + Claude review + human review) ─▶ merge
   ─▶ /release-notes ─▶ deploy (manual approval) ─▶ /retro ─▶ update CLAUDE.md / conventions
```

`/deliver-prd PRD-XX` drives the whole loop with human checkpoints. Skills live in `.claude/skills/`,
specialist subagents in `.claude/agents/`. Human gates are never skipped: PRD approval, design
approval, PR merge, production deploy.

## Traceability IDs (use them everywhere)

- PRD: `PRD-03` · Requirement: `FR-03.2` · Story: `S-03-07` · ADR: `ADR-0004` · AI feature: `AI-01`.
- Branch: `feat/S-03-07-short-slug` (or `fix/`, `chore/`, `docs/`).
- Commit: Conventional Commits with the story ID — `feat(issues): add issue links [S-03-07]`.
- PR title: `[S-03-07] Add issue links`; PR body uses `.github/pull_request_template.md`.
- Tests: xUnit `[Trait("Story", "S-03-07")]`; Playwright `test.describe('S-03-07 …')`.

## Tech stack

- Backend: .NET 10, ASP.NET Core minimal APIs, EF Core 10 (Azure SQL), FluentValidation,
  Microsoft.Extensions.AI + Azure OpenAI, Azure.Search.Documents, OpenTelemetry, .NET Aspire for local dev.
- Frontend: Angular 22 (standalone components, signals, new control flow), Angular CDK, MSAL Angular,
  `@microsoft/signalr`, generated API client from OpenAPI.
- Azure: Container Apps (API, Worker, and the SPA on nginx), Azure SQL, Blob, Service Bus, AI Search, Azure OpenAI (AI Foundry),
  AI Content Safety, SignalR Service, Key Vault, App Insights, Front Door, Entra External ID.
- IaC/CI: Bicep + `azd`, GitHub Actions with OIDC to Azure, Claude Code GitHub Action.

## Commands

Prerequisites: .NET 10 SDK, Node 22, Docker (for the local stack).

```bash
dotnet build TaskManager.sln
dotnet test --solution TaskManager.sln             # Microsoft.Testing.Platform runner (global.json)
dotnet test --project tests/TaskManager.IntegrationTests --filter-trait "Category=Isolation"   # needs Docker
dotnet format TaskManager.sln --verify-no-changes
dotnet tool restore && dotnet dotnet-ef migrations add S03_07_<Name> --project src/TaskManager.Infrastructure \
  --startup-project src/TaskManager.Infrastructure --output-dir Persistence/Migrations
dotnet run --project src/TaskManager.AppHost          # local stack: SQL, Azurite, Service Bus emulator, API, Worker, web on :4200
cd web && npm ci && npm run lint && npm test && npm run build
cd web && npm run api:generate                       # after any API change; npm run api:check verifies (CI once the step from #26 is applied)
cd tests/e2e && npm ci && npx playwright test --trace off   # against a running stack (E2E_BASE_URL, default :4200)
```

Always run build + tests for every area you touched before declaring a task done.

## Architecture rules (non-negotiable)

1. **Modular monolith, vertical slices.** One API + one Worker. Features live in
   `src/TaskManager.Api/Features/<Area>/<UseCase>` (endpoint + request + handler + validator together).
   Domain rules go in `TaskManager.Domain`, infrastructure in `TaskManager.Infrastructure`.
2. **Tenant isolation everywhere.** Every tenant-owned entity implements `ITenantOwned` (has `TenantId`).
   EF Core global query filters + Azure SQL row-level security apply. Never call `IgnoreQueryFilters()`
   outside `Infrastructure/Admin`. Every search query, SignalR group, blob path and AI prompt is scoped by
   `TenantId`. Every new endpoint gets a cross-tenant test (see `tests/CLAUDE.md`).
3. **AI only through `AiGateway`.** No direct Azure OpenAI calls elsewhere. Prompts are versioned files
   in `prompts/`. AI output is a *suggestion*; nothing AI-generated is persisted without a user action.
4. **Events via outbox.** State changes that others react to write an `OutboxMessage` in the same
   transaction; the Worker publishes to Service Bus.
5. **Config, not constants.** Model deployment names, endpoints and limits come from configuration
   (Key Vault / App Configuration). Never hardcode secrets, keys or connection strings; use managed identity.
6. **EU/UK residency.** Never add a service, SDK call or telemetry sink that sends tenant data outside the
   tenant's region. If unsure, stop and ask.
7. Changing an architecture rule requires a new ADR (`/new-adr`) approved by the human.

## Working rules for Claude

- **One story per branch and PR.** Small, reviewable diffs (aim < 400 changed lines excluding generated code).
- **Test first** where practical: write the failing acceptance test from the story's Given/When/Then.
- **Never** push to `main`, force-push shared branches, merge your own PR, edit `.github/workflows/`
  or `infra/` production parameters without the story explicitly requiring it.
- **Ambiguity:** if a requirement is unclear, ask. If working autonomously (GitHub Action), choose the
  most conservative option and list it under "Assumptions" in the PR.
- **Keep docs alive:** update the PRD status, backlog checkbox, design note and OpenAPI spec in the same PR.
- **Learn:** when a reviewer corrects a repeated mistake, propose a one-line rule for this file or a nested
  `CLAUDE.md` in the PR (via `/retro`).
- Do not add new dependencies (NuGet/npm) without noting why in the PR.
- Platform packages (.NET `Microsoft.*`, Angular, TypeScript, `@types/node`) stay on the platform's major line;
  `.github/dependabot.yml` ignores their majors. Platform upgrades are a deliberate, all-together change with an ADR.
- Use GitHub only through `gh api` REST calls (`docs/sdlc/github-rest.md`); `gh pr`/`gh issue` use GraphQL,
  which cloud sessions block.
- Do not put model names or vendor model IDs in code comments, commits or PR text.
