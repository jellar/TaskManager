# PRD-01 — Platform foundation and developer experience

| Field | Value |
| --- | --- |
| Status | In delivery |
| Owner | Product owner |
| Phase | Weeks 1–2 |
| Depends on | PRD-00 |
| Requirement IDs | FR-01.1 – FR-01.10 |

## 1. Summary
Create the buildable, deployable, observable skeleton every later PRD builds on: .NET solution, Angular
workspace, local stack with .NET Aspire, CI quality gates, Bicep infrastructure for one regional stamp,
observability, and architecture tests that enforce `CLAUDE.md` rules. Exit gate: a "hello tenant" endpoint
deployed to staging (North Europe) through the pipeline, with isolation and architecture tests running in CI.

## 2. Goals and non-goals
**Goals:** one-command local run; green CI on every PR; reproducible staging deploy via OIDC; conventions
enforced by tests rather than reviews. **Non-goals:** production deployment, UK stamp (PRD-13), business features.

## 3. Users and scenarios
1. Developer/agent clones the repo, runs `dotnet run --project src/TaskManager.AppHost`, and gets API, Worker,
   Angular dev server, SQL Server, Azurite and Service Bus emulator with the Aspire dashboard.
2. Agent opens a PR; CI runs format, build, tests, isolation, architecture tests and frontend checks.
3. Human runs `deploy.yml` (staging, northeurope) and the stamp is provisioned and deployed with `azd`.

## 4. Functional requirements
| ID | Requirement | Priority |
| --- | --- | --- |
| FR-01.1 | `TaskManager.sln` with projects per `docs/architecture/architecture.md`; `Directory.Build.props` (nullable, warnings as errors, analyzers), `global.json` pinning .NET 10 SDK, `.editorconfig`. | Must |
| FR-01.2 | Angular 22 workspace in `web/` with ESLint, unit test runner, Angular Material, routing shell, environment config per stamp. | Must |
| FR-01.3 | .NET Aspire AppHost wiring API, Worker, Angular (npm app), SQL Server, Azurite, Service Bus emulator; ServiceDefaults with OpenTelemetry, health checks (`/health/live`, `/health/ready`), resilience. | Must |
| FR-01.4 | API skeleton: minimal API endpoint groups, `/api/v1` prefix, problem+json, OpenAPI document, API versioning, correlation IDs. | Must |
| FR-01.5 | OpenAPI → TypeScript client generation script (`npm run api:generate`) and a CI check that the client is up to date. | Should |
| FR-01.6 | Architecture tests (NetArchTest) for the dependency rules in `architecture.md` and `CLAUDE.md`. | Must |
| FR-01.7 | Integration test harness: `WebApplicationFactory` + Testcontainers SQL + Respawn + `TestTenants` fixture (A and B). | Must |
| FR-01.8 | Bicep stamp (`infra/main.bicep`, AVM modules): Container Apps env + API + Worker + SPA (nginx container app; Static Web Apps cannot be created in the stamp regions available to us, decided 2026-12-06), Azure SQL (serverless), Storage, Service Bus, Key Vault, Log Analytics + App Insights, managed identities + RBAC; `azure.yaml` for `azd`. AI resources added by PRD-08. | Must |
| FR-01.9 | GitHub OIDC federated credential setup documented in `infra/README.md`; `deploy.yml` deploys staging. | Must |
| FR-01.10 | Observability baseline: tenant ID enrichment on traces/logs, dashboard for request rate/latency/errors, alert on 5xx > 2% for 5 min. | Should |

## 5. Story seeds
- S-01-01 Backend solution skeleton (FR-01.1, 01.4) — `dotnet build`/`test` green with a sample endpoint test.
- S-01-02 Angular workspace (FR-01.2) — `npm run lint/test/build` green; shell with header and empty home route.
- S-01-03 Aspire local stack (FR-01.3) — all resources healthy in dashboard.
- S-01-04 Test harness + architecture tests (FR-01.6, 01.7).
- S-01-05 Bicep stamp + azd + OIDC deploy to staging (FR-01.8, 01.9) — `azd provision --preview` clean.
- S-01-06 OpenAPI client generation (FR-01.5).
- S-01-07 Observability baseline (FR-01.10).

## 6–8. Data, API, UI
No business data. API: `GET /api/v1/ping` (authenticated in PRD-02), health endpoints. UI: app shell only.

## 9. Non-functional requirements
CI wall time < 10 min; local cold start < 3 min; no secrets in repo (secret scanning on); all Azure resources in
`northeurope` for staging (West Europe refused new subscriptions, 2026-12-06); tags per `infra/CLAUDE.md`.

## 11. Acceptance and test plan
CI passes on an empty feature; architecture tests fail when a rule is deliberately broken (verified once in PR);
staging deploy succeeds from `deploy.yml`; health endpoints return 200 in staging.

## 12. Telemetry
Request metrics, dependency calls, exceptions; `service.name` = `taskmanager-api` / `taskmanager-worker`.

## 13. Open questions
- [ ] Azure subscription and resource-group naming convention?
- [ ] Use Azure SQL Database Hyperscale later or keep General Purpose? (cost)
