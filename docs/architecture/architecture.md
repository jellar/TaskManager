# Architecture — TaskManager

TaskManager is a modular monolith (one ASP.NET Core API + one Worker on Azure Container Apps) with an
Angular SPA, deployed as identical **regional stamps** (West Europe, UK South) so tenant data never
leaves its region. Full rationale: PRD-00 and the ADRs below.

```mermaid
flowchart LR
  user([User browser]) --> fd[Front Door + WAF]
  fd --> swa[Angular SPA<br/>Container App, nginx]
  fd --> api
  swa -- OIDC --> entra[Entra External ID]
  subgraph stamp[Regional stamp: West Europe or UK South]
    subgraph aca[Azure Container Apps]
      api[API<br/>ASP.NET Core 10<br/>AiGateway]
      worker[Worker<br/>outbox, indexer, notifications]
    end
    api --> sql[(Azure SQL<br/>RLS + outbox)]
    api --> blob[(Blob Storage)]
    api --> search[(Azure AI Search)]
    api --> aoai[Azure OpenAI]
    api --> cs[AI Content Safety]
    api --> signalr[SignalR Service]
    worker --> sb[[Service Bus]]
    sb --> worker
    worker --> search
    worker --> aoai
    kv[Key Vault] -.-> api & worker
    ai[App Insights] -.-> api & worker
  end
```

## Solution layout (created by S-01-01)

```
TaskManager.sln
src/
  TaskManager.AppHost/          .NET Aspire orchestration for local dev
  TaskManager.ServiceDefaults/  OpenTelemetry, health checks, resilience defaults
  TaskManager.Api/              Minimal APIs; Features/<Area>/<UseCase>/ vertical slices
  TaskManager.Domain/           Entities, value objects, domain rules (no infrastructure refs)
  TaskManager.Infrastructure/   EF Core, tenancy, AiGateway, search, blob, messaging
  TaskManager.Worker/           Outbox publisher, Service Bus consumers, indexer, notifications
web/                            Angular 22 workspace (app in web/src/app)
tests/
  TaskManager.UnitTests/
  TaskManager.IntegrationTests/ WebApplicationFactory + Testcontainers; Isolation category
  TaskManager.ArchitectureTests/ NetArchTest layer rules
  e2e/                          Playwright
evals/TaskManager.Evals/        AI evaluation runner (PRD-08)
prompts/                        Versioned prompt files (PRD-08..11)
infra/                          Bicep modules + main.bicep; azure.yaml at repo root
```

## Dependency rules (enforced by `tests/TaskManager.ArchitectureTests`)

- `Domain` → nothing. `Infrastructure` → `Domain`. `Api`/`Worker` → `Domain`, `Infrastructure`.
- Only `Infrastructure/Ai` references the Azure OpenAI SDK.
- Only `Infrastructure/Admin` may call `IgnoreQueryFilters()`.
- `ServiceDefaults` references no TaskManager project; the AppHost runs projects by path and references none.

## ADR index

| ADR | Title | Status |
| --- | --- | --- |
| [0001](adr/0001-modular-monolith.md) | Modular monolith with vertical slices | Accepted |
| [0002](adr/0002-multi-tenancy-shared-schema-rls.md) | Shared-schema multi-tenancy with RLS | Accepted |
| [0003](adr/0003-regional-stamps-residency.md) | Regional stamps for EU/UK residency | Accepted |
| [0004](adr/0004-outbox-service-bus.md) | Transactional outbox + Service Bus | Accepted |
| [0005](adr/0005-ai-gateway.md) | Single AiGateway for all AI calls | Accepted |
| [0006](adr/0006-ai-sdlc-claude-code-github.md) | AI SDLC with Claude Code + GitHub | Accepted |
| [0007](adr/0007-angular-22-frontend-baseline.md) | Angular 22 as frontend baseline (replaces 20) | Accepted |
