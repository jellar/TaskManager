# Design — PRD-01 Platform foundation and developer experience

Status: Approved (2026-12-01) · Stories: S-01-01 … S-01-10 · ADRs: 0001, 0003, 0007 (Accepted)

PRD-01 is built as a .NET 10 solution (API, Worker, Migrator, Aspire AppHost) plus an Angular 22 app. A single
`azd` project deploys them to one regional stamp: Container Apps for the API, Worker and SPA (nginx),
and Azure SQL accessed only through managed identities. Six decisions need your attention; they are summarised in
§10 and marked **[Decision]** where they appear.

## 1. Context and scope

Delivers FR-01.1–FR-01.10 as planned in `docs/backlog/PRD-01.md`. No business entities, no authentication
(PRD-02 adds Entra ID; `/api/v1/ping` stays anonymous). Versions are pinned centrally and set to the newest
patch when each story is implemented:

| Component | Version line | Notes |
| --- | --- | --- |
| .NET SDK / runtime | 10.0.x (LTS) | `global.json` `rollForward: latestFeature` |
| Aspire | 17.x (17.0.1) | `AddDotnetProject(name, path)` replaces `AddProject<T>`; JavaScript hosting via `Aspire.Hosting.JavaScript` — S-01-04 |
| EF Core | 10.0.x | SQL Server provider; EF 9+ migration locking makes concurrent `Migrate()` safe |
| Angular / Material | 22.x **[Decision: ADR-0007]** | Angular 20 left LTS on 2026-11-28 |
| Unit tests | xUnit v3 on Microsoft.Testing.Platform; Vitest (Angular CLI builder) | MTP opted in via `global.json` (required by .NET 10 SDK for xUnit v3) — S-01-01 |
| Integration tests | Testcontainers.MsSql, Respawn | SQL Server 2022 image |
| Architecture tests | NetArchTest.eNhancedEdition 1.4.x | Maintained, API-compatible fork; NetArchTest.Rules has had no release since 2021 — S-01-06 |
| API docs | Microsoft.AspNetCore.OpenApi + Microsoft.Extensions.ApiDescription.Server; Scalar (dev only) | |
| TS client | ng-openapi-gen | Needs OpenAPI 3.0 output **[Decision]** |
| IaC | Bicep + Azure Verified Modules, azd | Module versions pinned in each `module` reference |

## 2. Solution structure and data

```
TaskManager.sln
global.json  Directory.Build.props  Directory.Packages.props  .editorconfig  azure.yaml
src/
  TaskManager.AppHost/            Aspire orchestration (local only — not used for deployment) [S-01-04]
  TaskManager.ServiceDefaults/    OTel, health, resilience, service discovery            [S-01-04]
  TaskManager.Api/                Program.cs, Endpoints/ (IEndpointGroup), Features/, Infrastructure glue
    Features/Platform/Ping/       PingEndpoint, EchoRequest, EchoValidator               [S-01-01/02]
    openapi/v1.json               generated at build                                     [S-01-02]
    Dockerfile                                                                       [S-01-09]
  TaskManager.Domain/             (empty marker types until PRD-02)
  TaskManager.Infrastructure/     Persistence/TaskManagerDbContext, Migrations/, Telemetry/   [S-01-05/10]
  TaskManager.Worker/             Web SDK host: placeholder BackgroundService + health endpoints [S-01-01/04]
  TaskManager.Migrator/           Console: apply migrations, ensure DB users for app identities [S-01-09]
web/                              Angular 22 workspace                                     [S-01-03]
tests/
  TaskManager.UnitTests/
  TaskManager.IntegrationTests/   ApiFactory, SqlServerFixture, TestTenants, Isolation sample [S-01-05]
  TaskManager.ArchitectureTests/                                                         [S-01-06]
  e2e/                            Playwright project                                     [S-01-07]
infra/
  main.bicep  main.parameters.json  abbreviations.json
  modules/ monitoring.bicep identity.bicep keyvault.bicep registry.bicep sql.bicep storage.bicep
           servicebus.bicep containerapps-env.bicep apps.bicep staticwebapp.bicep alerts.bicep workbook.bicep
```

**Build rules (`Directory.Build.props`):** `TargetFramework net10.0`, `Nullable enable`, `ImplicitUsings enable`,
`TreatWarningsAsErrors true`, `AnalysisLevel latest-recommended`, `EnforceCodeStyleInBuild true`.
**Not** `InvariantGlobalization`: Microsoft.Data.SqlClient throws in invariant mode (found in S-01-04). `Directory.Packages.props` uses `ManagePackageVersionsCentrally`.

**Data:** `TaskManagerDbContext` with no entities and a baseline migration `<ts>_S01_05_Baseline` (C# names cannot contain hyphens). Connection:
- Local: Aspire SQL Server resource reference (`ConnectionStrings:taskmanager`).
- Azure: `Server=tcp:<server>.database.windows.net;Database=taskmanager;Authentication=Active Directory Managed Identity;User Id=<UAMI client id>;Encrypt=True`
  — no password exists anywhere. `EnableRetryOnFailure()` on.
- Migrations apply automatically only when `ASPNETCORE_ENVIRONMENT=Development`; in Azure only the Migrator applies them (§6).

## 3. API contract

| Method | Path | Request | Response | Auth | Notes |
| --- | --- | --- | --- | --- | --- |
| GET | `/api/v1/ping` | — | 200 `{ "status": "ok", "version": "<assembly informational version>", "region": "<stamp>" }` | Anonymous | Used by SPA home page and smoke tests |
| POST | `/api/v1/ping/echo` | `{ "message": string(1..200) }` | 200 `{ "message": string }`; 400 ValidationProblem | Anonymous | Exists only to prove validation conventions; removed in PRD-03 |
| GET | `/health/live` | — | 200 `Healthy` | Anonymous | Process up; no dependency checks |
| GET | `/health/ready` | — | 200/503 `{ "status": "...", "checks": { "sql": "Healthy" } }` | Anonymous | Check names + status only; no exception text |
| GET | `/openapi/v1.json` | — | OpenAPI 3.0 document | Anonymous | Scalar UI at `/scalar` in Development only |

Conventions (documented in `src/CLAUDE.md`, enforced by review):
- **Endpoint groups:** `public interface IEndpointGroup { void Map(IEndpointRouteBuilder app); }`, discovered by assembly
  scan at startup and mapped under `app.MapGroup("/api/v1")`. One group per feature area.
- **Errors:** `AddProblemDetails()` customised to add `traceId` and `correlationId`; `UseExceptionHandler()` +
  `UseStatusCodePages()`; exception detail only in Development.
- **Validation:** FluentValidation with a generic `ValidationFilter<T>` endpoint filter returning
  `TypedResults.ValidationProblem`. (.NET 10's built-in minimal-API validation is not used, so one style is used everywhere.)
- **Correlation:** middleware reads `X-Correlation-ID`; accepted only if it matches `^[A-Za-z0-9\-]{1,64}$`, otherwise a new
  GUID is generated. Echoed in the response header, added to the logging scope and as Activity tag `correlation.id`.
- **Versioning:** URL prefix only (`/api/v1`); no Asp.Versioning package until a v2 is needed.
- **OpenAPI:** `AddOpenApi(o => o.OpenApiVersion = OpenApi3_0)` **[Decision]** so ng-openapi-gen can consume it; build-time
  document via `Microsoft.Extensions.ApiDescription.Server` with `OpenApiDocumentsDirectory=openapi`.
- **CORS:** policy `spa` allows exactly the origins in config `Cors:AllowedOrigins` (local dev server, staging SPA container app host); no wildcard.

## 4. Events (outbox)

None in PRD-01. Service Bus namespace and the Worker host exist so PRD-03/07 can add the outbox (ADR-0004).

## 5. UI (Angular 22, S-01-03 and S-01-07)

- **Bootstrap:** `main.ts` fetches `/config.json` (`{ apiBaseUrl, region, environment }`) and then calls
  `bootstrapApplication`, providing it as `APP_CONFIG`. If the fetch fails, `main.ts` renders a static
  "Configuration unavailable" message instead of a blank page. One build artifact serves every stamp.
- **App config:** zoneless (`provideZonelessChangeDetection()`), `provideRouter` with lazy `features/home` and
  `features/not-found` (`**`), `provideHttpClient(withFetch(), withInterceptors([correlationIdInterceptor]))`.
- **Shell:** `core/layout/shell.component` (Material toolbar + sidenav), header shows product name and a placeholder user
  menu (PRD-02 wires MSAL). Light/dark Material themes via `mat.theme()`; respects `prefers-color-scheme`.
- **Home:** `features/home/home.page` calls the generated `SystemService.ping()` through an `httpResource`/signal; states:
  loading, ok ("API status: ok · region"), error (message + Retry button). `data-testid` on each state.
- **Generated client:** `npm run api:generate` → `ng-openapi-gen --input ../src/TaskManager.Api/openapi/v1.json --output src/app/api`;
  `npm run api:check` regenerates into a temp dir and diffs. `src/app/api/**` excluded from ESLint and coverage.
- **Local dev:** `proxy.conf.js` reads Aspire-injected `services__api__https__0` / `services__api__http__0` and proxies `/api`
  and `/health`, so no CORS is needed locally. Local `config.json` sets `apiBaseUrl: ""` (same origin through the proxy).
- **Tests:** Vitest + Angular Testing Library for shell, home states and not-found; axe check on the shell (0 serious/critical).
- **As built in S-01-03:** zoneless is the Angular 22 default (no `provideZonelessChangeDetection()` call, no zone.js);
  the root providers come from `createAppConfig(config)` after `loadAppConfig()`; the correlation-ID interceptor is
  deferred to S-01-07 (first API call). Fonts are self-hosted (`@fontsource/roboto`) and icons are inline SVG — no
  Google Fonts/CDN requests (residency). Production builds disable critical-CSS inlining so a strict CSP needs no
  `unsafe-inline` script. Colour contrast is checked with axe in Chromium (jsdom cannot compute it).

## 6. Infrastructure and deployment (S-01-08, S-01-09, S-01-10)

```mermaid
flowchart LR
  subgraph rg[rg-taskmanager-staging-northeurope]
    acr[Container Registry<br/>admin user off]
    cae[Container Apps env<br/>Consumption, Log Analytics]
    api[ca-api<br/>external ingress, min 1<br/>init container: migrator]
    wrk[ca-worker<br/>no ingress, min 1]
    swa[ca-web: nginx<br/>SPA + config.json]
    sql[(Azure SQL<br/>Entra-only auth<br/>GP serverless)]
    st[(Storage<br/>shared key off)]
    sb[[Service Bus<br/>local auth off]]
    kv[Key Vault<br/>RBAC]
    mon[Log Analytics + App Insights<br/>workbook + 5xx alert]
  end
  idApi[[id-api]] --> api
  idWrk[[id-worker]] --> wrk
  idMig[[id-migrator]] -- init container only --> api
  idWeb[[id-web]] --> swa
  api --> sql & st & sb & kv
  wrk --> sql & sb & kv
  acr -. AcrPull .-> idApi & idWrk & idWeb
  idMig -. SQL Entra admin .-> sql
```

**Naming (approved default):** resource group `rg-taskmanager-<env>-<region>`; resources
`<abbr>-tm-<env>-<region>-<uniqueString(rg.id) first 5>` from `infra/abbreviations.json` (storage/ACR without dashes).
Tags on all: `app=taskmanager`, `env`, `region`, `costCenter`, plus `azd-service-name` on deployable resources.

**Parameters:** `main.bicep` is subscription-scoped (creates the RG). Inputs come from the azd environment through
`main.parameters.json`: `environmentName` (`AZURE_ENV_NAME`, e.g. `tm-staging-northeurope`), `location` (`AZURE_LOCATION`,
`@allowed(['westeurope','northeurope','uksouth','ukwest'])`), `costCenter`, `alertEmail` (`ALERT_EMAIL`), `sqlSkuName`
(default `GP_S_Gen5_2`). **[Decision]** This replaces the `parameters/staging-westeurope.bicepparam` file named in S-01-08 AC5:
azd environments already hold env + region, and production values stay out of git (`.azure/` is git-ignored).
`infra/CLAUDE.md` is updated to match.

**Identity and access (no keys anywhere):**

| Identity | Roles |
| --- | --- |
| `id-api` | AcrPull (ACR); Key Vault Secrets User; Storage Blob Data Contributor; Azure Service Bus Data Sender; Monitoring Metrics Publisher (App Insights, S-01-10); DB user `db_datareader`, `db_datawriter` |
| `id-worker` | AcrPull; Key Vault Secrets User; Azure Service Bus Data Receiver + Sender; Monitoring Metrics Publisher (S-01-10); DB user `db_datareader`, `db_datawriter` |
| `id-web` | AcrPull only (image pull; `identitySettings` lifecycle `None`, so nginx never gets a token) — S-01-09 |
| `id-migrator` | SQL server Entra admin (only identity with DDL rights); exposed to the migrator init container only (`identitySettings` lifecycle `Init`) |
| GitHub OIDC app (per environment) | Contributor + Role Based Access Control Administrator on the **subscription** (`main.bicep` creates the RG), the latter conditioned to the six data-plane roles above for service principals only; Contributor covers image push (as built in S-01-09, `infra/README.md`) |

Storage `allowSharedKeyAccess: false`, Service Bus `disableLocalAuth: true`, Key Vault RBAC mode, purge protection on.
SQL `azureADOnlyAuthentication: true`, public network access enabled with the "Allow Azure services" rule only
**[Decision — risk accepted for staging; private endpoints before PRD-13]**.

**Migrations — [Decision]:** the API container app runs `TaskManager.Migrator` as an **init container** (same release
pipeline, own image, env `AZURE_CLIENT_ID=<id-migrator client id>`). Each time a replica starts (new revision, scale-out,
restart) it:
1. applies EF migrations (`Database.MigrateAsync()`; EF's migration lock serialises replicas),
2. ensures database users for `id-api`/`id-worker` with `CREATE USER [name] WITH SID = <client id as SID>, TYPE = E`
   (no Entra directory lookup needed) and grants roles — idempotent,
3. exits 0; a failure blocks the revision, so the old revision keeps serving.
Migration rule added to `src/CLAUDE.md`: migrations must be backward compatible with the previous release (expand/contract).

**azd project (`azure.yaml`):**

| Service | project | language | host | Build |
| --- | --- | --- | --- | --- |
| api | `src/TaskManager.Api` | docker | containerapp | `src/TaskManager.Api/Dockerfile` (multi-stage, chiseled `aspnet:10.0-noble-chiseled-extra` runtime — includes ICU, required by SqlClient — non-root) |
| worker | `src/TaskManager.Worker` | docker | containerapp | `src/TaskManager.Worker/Dockerfile` |
| web | `web` | docker | containerapp | `web/Dockerfile` (node build → `nginx-unprivileged`) |

Explicit Dockerfiles are used **[Decision]** because azd's Dockerfile-less .NET build path is documented for Aspire AppHost
projects but not confirmed for plain projects. See the S-01-09 as-built note for the migrator image and the SPA host.

**GitHub OIDC:** `infra/README.md` documents `azd pipeline config --provider github --auth-type federated` (or the manual
steps): one Entra app per GitHub environment, federated subject `repo:<owner>/<repo>:environment:staging`, secrets
`AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID` in the GitHub `staging` environment, plus the optional
variable `ALERT_EMAIL`. `deploy.yml` takes `environment`, `region` (the four allowed regions, default `northeurope`) and
`action`: `preview` (default, `azd provision --preview`) or `deploy` (`azd up --no-prompt`). It sets `TM_ENVIRONMENT_TYPE`
from the environment input. *(Proposed after S-01-09, 2026-12-12: the workflow offered only `westeurope`/`uksouth`, had no
preview, and left `TM_ENVIRONMENT_TYPE` at its `staging` default for production runs. Protected path: you apply the diff.)*

**Observability (S-01-10):**
- ServiceDefaults: OTel logs/traces/metrics; OTLP exporter when `OTEL_EXPORTER_OTLP_ENDPOINT` is set (local Aspire dashboard);
  `UseAzureMonitor()` (Azure.Monitor.OpenTelemetry.AspNetCore) when `APPLICATIONINSIGHTS_CONNECTION_STRING` is set (Azure).
  `service.name` from `OTEL_SERVICE_NAME` = `taskmanager-api` / `taskmanager-worker`.
- Tenant enrichment: `ITenantIdAccessor` (Infrastructure/Telemetry) with `NullTenantIdAccessor`; middleware sets Activity tag
  `tenant.id` and a log scope when a value exists. PRD-02 registers the real implementation.
- PII: HTTP body logging off; request logging limited to method, route template, status, duration; `Microsoft.Extensions.Compliance.Redaction`
  registered for later `[PersonalData]` classifications.
- Bicep: workbook (requests/min, p50/p95 duration, failure rate per `cloud_RoleName`), scheduled query alert
  `5xx / total > 2% over 5 min, evaluated every 5 min`, action group email = `alertEmail`.

## 7. Security and privacy (STRIDE)

| Threat | Surface | Mitigation |
| --- | --- | --- |
| Spoofing | CI deploying to Azure | GitHub OIDC federated credential scoped to `environment:staging`; no client secrets; `production` environment needs reviewer |
| Spoofing | Service-to-service | User-assigned managed identities; local auth disabled on Storage/Service Bus/SQL |
| Tampering | Container images | ACR admin user disabled; pull via AcrPull identity; images tagged by commit SHA; Dependabot for base images |
| Tampering | Schema changes | Only `id-migrator` has DDL, and only the init container can get its token (`identitySettings`); app identities get data-reader/writer only |
| Repudiation | Deploys | GitHub environment approvals and run logs; azd deployment history in the RG |
| Information disclosure | Health endpoints | Return check names and status only; no exception text or connection details |
| Information disclosure | Error responses | problem+json without stack traces outside Development |
| Information disclosure | Logs/telemetry | No bodies or headers logged; telemetry stays in the stamp's Log Analytics workspace (NFR-01) |
| Information disclosure | SQL public endpoint | Entra-only auth + Azure-services rule; private endpoint before beta (risk R3) |
| Denial of service | Anonymous ping/echo | Container Apps scale limits; echo removed in PRD-03; rate limiting arrives with PRD-02 middleware |
| Elevation of privilege | Correlation header | Strict format validation; never used for authorization |
| Elevation of privilege | CORS | Exact origin allow-list from config; credentials not allowed until PRD-02 |

Data inventory: no personal data added in PRD-01 (IP addresses in platform logs are already listed).

## 8. Flows

```mermaid
sequenceDiagram
  participant B as Browser (SPA)
  participant S as SPA (Container App, nginx)
  participant A as API (Container Apps)
  participant Q as Azure SQL
  B->>S: GET / and /config.json
  S-->>B: SPA bundle + {apiBaseUrl, region}
  B->>A: GET /api/v1/ping (X-Correlation-ID)
  A-->>B: 200 {status: ok, version, region} (X-Correlation-ID echoed)
  Note over A,Q: /health/ready checks SQL with id-api token
```

```mermaid
sequenceDiagram
  participant GH as deploy.yml (OIDC)
  participant AZ as azd
  participant R as ACR
  participant CA as Container Apps
  participant M as Migrator (init container)
  GH->>AZ: azd up --no-prompt
  AZ->>AZ: provision (main.bicep)
  AZ->>R: build + push api (with migrator), worker, web images
  AZ->>CA: new api revision
  CA->>M: run init container (id-migrator)
  M->>M: migrate + ensure DB users
  M-->>CA: exit 0
  CA->>CA: start api, probes /health/ready
  AZ->>CA: new web revision; nginx writes config.json + CSP from env
```

## 9. Per-story implementation notes and test strategy

### S-01-01 Backend solution skeleton
Create the solution and projects in §2 (AppHost/ServiceDefaults/Migrator come later). `Program.cs` minimal; `PingEndpoint`
in `Features/Platform/Ping` (not `System`, which would shadow the `System` namespace). Worker = `Microsoft.NET.Sdk.Web` with `HeartbeatService : BackgroundService` (logs start, honours
cancellation) — Web SDK so it can expose health endpoints later. Tests: unit test for `HeartbeatService` cancellation;
`WebApplicationFactory` smoke test for ping (moves into IntegrationTests in S-01-05). CI backend job becomes active.

### S-01-02 API conventions
*As built:* echo lives in its own slice `Features/Platform/Echo`; endpoints are tagged per area (`Platform`); the build-time
document needs `--openapi-version OpenApi3_0` in the csproj (the runtime option does not apply to it) and the app skips
`ValidateOnStart` while `GetDocument.Insider` generates it; CORS origins are read through `CorsOptions` so per-stamp and
test configuration apply.
Add `IEndpointGroup` + scanner, ProblemDetails customisation, `ValidationFilter<T>`, `CorrelationIdMiddleware`, OpenAPI 3.0 +
build-time doc, Scalar in Development, CORS policy from config. Tests: 404 problem+json shape; thrown exception →
500 problem+json without stack trace (Production env in factory); echo validation 400; correlation header echo, generation and
rejection of invalid values; OpenAPI doc contains `/api/v1/ping`.

### S-01-03 Angular workspace and app shell
`ng new web --routing --style=scss --ssr=false` (Angular 22), add Material, ESLint (`@angular-eslint`), Vitest builder.
Implement §5 bootstrap, shell, home (static placeholder until S-01-07), not-found, themes. Add `public/config.json` for local
dev. Tests: shell renders nav + header; not-found route; axe on shell; config-failure rendering of `main.ts` helper (pure
function test). CI frontend job becomes active.

### S-01-04 Aspire local stack
*As built:* Aspire 17.0.1 (13.x was superseded) with `AddDotnetProject`; the web app runs on fixed port 4200 (matches
Development CORS) via `npm start` → `scripts/start.mjs` honouring `PORT`, and `proxy.conf.mjs` forwards `/api`, `/health`,
`/openapi` to the API. Readiness used a plain SQL check in S-01-04; S-01-05 replaced it with EF's
`AddDbContextCheck` (still named `sql`). Service Bus emulator defines topic `domain-events` with subscription `worker` (AppHost resource `domain-events-worker`; the emulator exits with code 139 when a topic has no subscription, fixed after S-01-04). Its log warns that the namespace is renamed to `sbemulatorns`; this is harmless because clients address entities by name only. The stamp's topic has the same `worker` subscription (`stamp.bicep`, policy test in `infra/tests/stamp.test.mjs`), so events published before a consumer exists are kept rather than dropped. Composition is covered by `tests/TaskManager.AppHostTests`
(app model only, no containers); a full Docker run is a manual/PR check.
AppHost: `AddSqlServer("sql").AddDatabase("taskmanager")` (persistent volume), `AddAzureStorage("storage").RunAsEmulator()`,
`AddAzureServiceBus("messaging").RunAsEmulator()`, `AddProject<Api>().WithReference(db).WaitFor(db)`, Worker likewise,
`AddJavaScriptApp("web", "../../web", "start")` with HTTP endpoint via `PORT` env and `.WithReference(api)` (confirm the exact
overload against aspire.dev during implementation). `npm start` = `ng serve --port ${PORT:-4200} --proxy-config proxy.conf.js`
(cross-platform form chosen during implementation). ServiceDefaults: health mapped in **all** environments (template maps them
only in Development) with `live`/`ready` tags; SQL check via `AddDbContextCheck` (after S-01-05) or `AddSqlServer` health check now.
Tests: integration test for `/health/ready` 503 when the SQL check fails (fake check); manual cold-start timing recorded in PR.

### S-01-05 EF Core baseline and integration test harness
*As built:* `AddTaskManagerPersistence` (SQL Server, retry on failure) plus EF `AddDbContextCheck` as the `sql`
readiness check, replacing S-01-04's plain check. Dev migration on startup is opt-in via `Database:MigrateOnStartup`
(the AppHost sets it), so `WebApplicationFactory` tests never migrate. Respawn 7 is skipped while the schema has no user
tables. A test-only `/__test/whoami` endpoint proves the test authentication. `dotnet-ef` is a local tool
(`dotnet-tools.json`).
DbContext + baseline migration; dev-only auto-migrate. Tests project: `SqlServerFixture` (Testcontainers, collection fixture),
`ApiFactory` replacing the connection string, Respawn checkpoint after each test, `TestAuthHandler` + `TestTenants`
(stub IDs: TenantA/TenantB × OrgAdmin/ProjectAdmin/Member/Viewer → `CreateClientFor(tenant, role)` adds test headers).
Sample `[Trait("Category","Isolation")]` test (placeholder asserting the harness works). Record CI duration in PR.

### S-01-06 Architecture tests
*As built:* NetArchTest.eNhancedEdition; besides type rules, a `.csproj` allow-list of project references (the
compiler drops unused references, so type rules alone miss them, and reverse layer edges are already compile errors
as cycles). Each rule was shown to fail on a scratch change (evidence in the PR).
NetArchTest rules from AC1–AC2; source-scan test for `IgnoreQueryFilters(` outside `src/TaskManager.Infrastructure/Admin/`
(walks `*.cs` from repo root located via `global.json`); skipped `ITenantOwned` test with reason. PR shows each rule failing
on a scratch change (output pasted, change not committed).

### S-01-07 Generated client and end-to-end ping
*As built:* ng-openapi-gen 1.1 generates a functional client (`Api.invoke(fn)` + `fn/platform/ping`), used by the Home
page through `resource()` with a 10 s `withTimeout` (the dev proxy can hold a dead-API request for minutes); the
correlation-ID interceptor lands here. `tests/e2e` is its own npm package (spec files cannot resolve packages from
`web/node_modules`); spec `s-01-07-ping.spec.ts` (no spaces). Initial bundle warning budget raised to 600 kB (Material
baseline, 118 kB transfer); the 1 MB error budget is unchanged.
ng-openapi-gen config + scripts (`api:generate`, `api:check`); home page uses `SystemService`; component tests for ok/error/retry.
Playwright project in `tests/e2e` (`baseURL` from env, default local Aspire web URL), spec `S-01-07 ping.spec.ts`. PR body includes the
`ci.yml` frontend step for `npm run api:check` for you to apply.

### S-01-08 Core infrastructure Bicep
*As built:* one `modules/stamp.bicep` composes the AVM modules directly (per-service wrapper files would only pass
parameters through). Short names `<abbr>-tm-<env>-<region>[-<suffix>]` (region codes weu/neu/uks/ukw) keep Key Vault
under 24 characters. The Container Apps environment takes the workspace by resource ID, so no Log Analytics shared key
passes through the template. SQL diagnostics are per database. Policy tests compile the template and assert the
guarantees (`infra/tests`). A minimal `azure.yaml` (infra only) enables `azd provision --preview`.
Modules in §6 except `apps.bicep`, `staticwebapp.bicep`, `alerts.bicep`, `workbook.bicep`. `az bicep build` + `az bicep lint` clean
(the agent can run these without Azure access if the Bicep CLI is installed). Outputs: names, endpoints, identity client IDs — no
secrets. You run `azd provision --preview` and paste the output.
**Staging region:** the first preview in `westeurope` was refused (`RequestDisallowedByAzure`: region not accepting
new customers on a new pay-as-you-go subscription). Staging moved to `northeurope`, already allowed and inside EU residency.
ADR-0003's production stamps (West Europe, UK South) are unchanged; a West Europe production stamp needs a region access
request on the production subscription, or a superseding ADR.
**Preview, 2026-12-12** (after the `worker` subscription, #41): `azd provision --preview` for `tm-staging-northeurope` on the
"New pay as you go" subscription succeeded. Staging has never been provisioned there (no resource group, no subscription-level
deployments), so the what-if lists the whole stamp as Create: 29 resources, among them `topics/domain-events/subscriptions/worker`.

### S-01-09 App deployment
Dockerfiles, `TaskManager.Migrator`, `apps.bicep` (api with init container, worker), `staticwebapp.bicep`, `azure.yaml` with hooks,
`infra/README.md` (OIDC setup). Verification by you: run `deploy.yml` (staging, northeurope); check `/health/ready` and the SPA.

*As built:*
- **SPA on a Container App (decided by you, 2026-12-06).** Static Web Apps can only be created in five regions and West Europe
  is the only European one, which this subscription refuses. `web/Dockerfile` builds the SPA and serves it from
  `nginx-unprivileged`; at start the container validates `API_BASE_URL`/`TM_REGION`/`TM_ENVIRONMENT`, writes `config.json`
  and renders a CSP whose `connect-src` is the stamp API (Angular needs `style-src 'unsafe-inline'`). It has its own
  pull-only identity (`id-web`).
- **Per-service deploy modules instead of `apps.bicep`/`staticwebapp.bicep`.** `azd deploy` uses its revision-based strategy:
  for each service it pushes the image and deploys `infra/app/<service>.bicep` with `<service>.parameters.json`, so
  configuration and image ship as one revision. The container app is a direct resource (azd looks for it among the
  deployment's top-level resources). Every parameter is a `main.bicep` output or `SERVICE_<NAME>_IMAGE_NAME`; policy tests
  check that wiring. No hooks are needed.
- **Migrator inside the API image** (`/app/migrator`) instead of its own image: azd sets one image per service, and bundling
  keeps the schema change and the code that needs it in one version. The init container runs
  `dotnet /app/migrator/TaskManager.Migrator.dll` with the migrator identity; the API container connects as `id-api`.
  Users are created from **client IDs** (Azure SQL's SID for service principals); an existing user with another SID fails
  the revision instead of silently keeping old grants. Config is validated before the database is touched.
- **SQL Entra admin `sid` fixed to the migrator's client ID** (S-01-08 used the object ID, which Azure SQL does not match).
- **SqlClient 8 needs `Microsoft.Data.SqlClient.Extensions.Azure`** for `Authentication=Active Directory Managed Identity`
  (Entra auth left the core package in 7.0); a unit test guards it.
- **`/health/ready` cached for 5 s** (output-cache policy: healthy and unhealthy, query string ignored, concurrent calls
  coalesced), so the public endpoint cannot multiply SQL load. Probes send `Host: localhost`; `AllowedHosts` is the
  ingress host plus `localhost`.
- **Identities scoped per container** (`identitySettings`, S-01-09 security review): the migrator identity is available
  to the init container only, so the internet-facing API process can never get a database-owner token; `id-api` and
  `id-worker` are `Main`, `id-web` is `None` (image pull only). A policy test checks every assigned identity.
- **Deploy principal**: Contributor plus a *conditioned* Role Based Access Control Administrator (only the stamp's five
  data-plane roles, only to service principals) instead of User Access Administrator; a policy test keeps the README's
  role list equal to the roles `stamp.bicep` grants.
- Storage, Service Bus and Key Vault: RBAC and `AZURE_CLIENT_ID` are in place, but no code uses them yet (PRD-03+), so AC2 is
  verified for SQL only.

### S-01-10 Observability baseline
ServiceDefaults exporters, `ITenantIdAccessor` + middleware, logging limits, `alerts.bicep` + `workbook.bicep`. Tests: enrichment
with a fake accessor (assert Activity tag + log scope via in-memory logger); test that request logging contains no body/header values.

**As built (S-01-10), differences from §6 Observability:**
- **Standalone exporter instead of the distro.** `Azure.Monitor.OpenTelemetry.Exporter` (`UseAzureMonitorExporter`) rather
  than `Azure.Monitor.OpenTelemetry.AspNetCore` (`UseAzureMonitor()`): ServiceDefaults already registers the ASP.NET Core,
  HTTP and runtime instrumentation (with the `/health` filter); the distro would register them a second time. Live Metrics
  is off (it streams request and exception samples to a second endpoint) and statsbeat is off
  (`APPLICATIONINSIGHTS_STATSBEAT_DISABLED`; it would report to a Microsoft endpoint in West Europe even for UK stamps).
  Sampling is off (`SamplingRatio = 1`, no rate limit) so the alert and workbook see every request; their KQL uses
  `sum(itemCount)` anyway. The exporter's offline retry storage stays on: it writes to the container's temp disk inside the
  stamp. `Microsoft.AspNetCore` and `System.Net.Http.HttpClient` stay at `Warning` in every appsettings file (URLs, with
  paths and queries, are logged at Information); an architecture test checks it.
- **Entra-only ingestion.** The exporter authenticates with the app's user-assigned identity (`AZURE_CLIENT_ID`); the stamp
  sets `disableLocalAuth: true` and grants Monitoring Metrics Publisher to `id-api` and `id-worker`. The connection string is
  read in `infra/app/<service>.bicep` from an `existing` reference, never passed through outputs.
- **Client IP masking turned on.** The AVM component module defaults `disableIpMasking` to `true`; S-01-08 inherited it, so
  client IPs were stored in full. Now `false`, with a policy test. Retention is the workspace's 30 days (the component's
  `retentionInDays` is set to match but is ignored for workspace-based components).
- **`ITenantIdAccessor` is resolved per request** (`InvokeAsync` parameter), so PRD-02 can register a scoped implementation;
  the middleware must then run after authentication (comment in `HttpConventions`). Enrichment logic is
  `TenantTelemetry.Enrich` in Infrastructure so the Worker can reuse it per message.
- **Redaction not registered yet.** `Microsoft.Extensions.Compliance.Redaction` has nothing to redact until PRD-02 adds
  classified personal data; it is deferred to that PRD instead of adding an unused dependency. AC3 is met by not logging
  request data at all: `TelemetryPrivacyTests` sends an email, a bearer token, a cookie and a body through ping, echo
  (valid and invalid) and an exception path under Production settings and finds none of them in log records, scopes or
  spans (OpenTelemetry already redacts query values in `url.query`); `PrivacyRuleTests` blocks `HttpLogging`/`W3CLogging`.
- **Alert** (`modules/alerts.bicep`): log alert on the App Insights `requests` table, `FailureRatePercent` per
  `cloud_RoleName` > 2, window and frequency 5 minutes, auto-resolve. The email action group (global resource) exists only when
  `ALERT_EMAIL` is set; its payload has the service name and rate, no tenant data. No minimum request count: in a quiet
  staging stamp one 5xx out of a few requests fires it (R7).
- **Workbook** (`modules/workbook.bicep`, plain resource: no AVM module exists): requests/min, p50/p95 duration and 5xx rate
  per `cloud_RoleName`, plus a per-service table; time range 1 h / 24 h / 7 d.
- **AC5** checked with the local stack: the API's request traces appear in the Aspire dashboard. Locally `service.name` is
  the Aspire resource name (`api`, `worker`); in Azure it is `taskmanager-api` / `taskmanager-worker`.

## 10. Decisions for approval, risks and open questions

**Decisions you approve with this design**
1. **ADR-0007:** Angular 22 instead of Angular 20 (20 is out of support). Accepting it also updates `CLAUDE.md`, `web/CLAUDE.md`, PRD-00/01 wording.
2. **OpenAPI 3.0 output** so the mature Angular generator (ng-openapi-gen) works; revisit 3.1 if the generator adds support.
3. **Parameters from azd environments** (`main.parameters.json`) instead of committed `.bicepparam` files; S-01-08 AC5 reworded accordingly.
4. **Migrations via a migrator init container** with its own identity as the only DDL principal.
5. **Explicit Dockerfiles** for API, Worker and Migrator.
6. **SQL public endpoint (Entra-only, Azure-services rule) for staging**; private endpoints before beta.

**Risks**

| ID | Risk | Mitigation |
| --- | --- | --- |
| R1 | Aspire JavaScript hosting API details differ from this note | Verify against aspire.dev in S-01-04; adjust note in the PR |
| R2 | azd cannot publish an image-only `migrator` service | Resolved in S-01-09: the migrator ships inside the API image, no hook needed |
| R3 | Staging SQL reachable from any Azure tenant's network (auth still required) | Entra-only auth; private endpoints story before PRD-13 |
| R4 | This sandbox has no .NET SDK, Docker or Azure access | Add the .NET 10 SDK to the cloud environment before S-01-01; Docker-dependent tests run in CI; Azure steps run by you |
| R5 | NetArchTest compatibility with .NET 10 | Resolved in S-01-06: maintained fork NetArchTest.eNhancedEdition works on .NET 10 |
| R6 | Readiness probes (API, Worker) reach SQL every 10 s, so the serverless database never auto-pauses: staging pays for its minimum vCores around the clock | Accepted for staging (S-01-09). Options if cost matters: point the Worker readiness probe at `/health/live` (it has no ingress) and lengthen the API interval, or scale staging to zero outside working hours |
| R7 | The 5xx alert has no minimum request count, so low staging traffic makes it noisy (one failure in a handful of requests) | Accepted as specified (2% over 5 min); add `Total >= N` to the query if it proves noisy |
| R8 | Personal data can still reach telemetry through exception messages (logged and recorded as span events) and through route segments (`url.path` is recorded in full; only query values are redacted) | No endpoint carries personal data yet (S-01-10). PRD-02/03: redact exception messages with `Microsoft.Extensions.Compliance.Redaction`, never put personal data in route segments (IDs only), and extend `TelemetryPrivacyTests` with each new endpoint |
| R9 | The deploy principal may assign the stamp's data roles to any service principal, including itself | Accepted for staging (dedicated subscription, `staging` environment limited to `main`). Before PRD-13: add `PrincipalId GuidNotEquals {deploy SP object ID}` to the README condition |

**Open questions:** none blocking. Production region rollout (UK South) is PRD-13.
