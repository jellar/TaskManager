# Testing conventions (tests/)

- xUnit v3 on Microsoft.Testing.Platform (opted in via `global.json`): run `dotnet test --solution TaskManager.sln`;
  filter isolation tests with `dotnet test --project tests/TaskManager.IntegrationTests --filter-trait "Category=Isolation"`
  (a solution-wide filter exits 8 "no tests ran" for the projects without matches); TRX via `--report-xunit-trx`. No `Microsoft.NET.Test.Sdk`/VSTest.
- Plain xUnit `Assert` (no assertion library until needed); naming `Should_<Outcome>_When_<Condition>` (CA1707 is off for `tests/`).
- Async tests pass `TestContext.Current.CancellationToken`. `BackgroundService.ExecuteAsync` runs on a background thread
  since .NET 10 — wait for an observable signal (log, state) instead of assuming it ran inside `StartAsync`.
- Tag every test: `[Trait("Story","S-XX-NN")]`. Isolation tests also `[Trait("Category","Isolation")]`.
- Every test class that starts a `WebApplicationFactory` gets `[Collection(SerialWebHostTests.Name)]` (no parallel
  host builds; concurrent factories can swap configuration).
- Integration harness (`tests/TaskManager.IntegrationTests/Harness`, S-01-05): put classes in
  `[Collection(SqlServerTestGroup.Name)]`, take `SqlServerFixture` in the constructor, call `sql.ResetAsync()` in
  `InitializeAsync`, host the API with `new ApiFactory(sql)` and authenticate with
  `factory.CreateClientFor(TestTenants.TenantA, TestRole.Member)`. Needs Docker (CI runners have it).
- Integration tests: `WebApplicationFactory<Program>` + Testcontainers `MsSqlContainer` (one per collection),
  Respawn to reset data. Use the `TestTenants` fixture that seeds **Tenant A** and **Tenant B** with users per role.
- For every endpoint on tenant data, add isolation tests: tenant B user gets **404** for read/update/delete of
  tenant A resources and never sees them in list/search results.
- Authorization tests: anonymous → 401; insufficient role → 403 (within own tenant).
- AI features: unit tests use a fake `IAiGateway`; quality is measured by `evals/`, not unit tests.
- Architecture tests (`tests/TaskManager.ArchitectureTests`, NetArchTest.eNhancedEdition, S-01-06): layer type
  dependencies, a `.csproj` project-reference allow-list (catches unused forbidden references), no Azure OpenAI SDK
  outside `TaskManager.Infrastructure.Ai`, no `IgnoreQueryFilters()` outside `src/TaskManager.Infrastructure/Admin/`;
  `ITenantOwned` rule is enabled in S-02-01. **Adding a `src/` project? Add it to `LayeringTests.AllowedProjectReferences`**
  (a test fails until you do). Never weaken a rule to make code pass — propose an ADR instead.
- `tests/TaskManager.AppHostTests` checks the Aspire app model (resources, references, waits) without starting containers;
  add an assertion there when you add a resource to `AppHost.cs`.
- E2E (`tests/e2e`, its own npm package, Playwright): one spec per journey named `s-XX-NN-<journey>.spec.ts` with
  `test.describe('S-XX-NN …')`; runs against a running stack (`E2E_BASE_URL`, default http://localhost:4200, i.e. the
  AppHost). Include an axe check (`@axe-core/playwright`, 0 serious/critical, light and dark) for new pages.
  `PLAYWRIGHT_CHROMIUM_PATH` reuses a preinstalled Chromium; otherwise `npx playwright install chromium`.
  Run with `--trace off` unless debugging.
- Never delete or weaken a failing assertion to make CI pass — fix the code or ask.
