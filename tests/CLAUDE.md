# Testing conventions (tests/)

- xUnit v3, FluentAssertions-style assertions (or Shouldly), naming `Should_<Outcome>_When_<Condition>`.
- Tag every test: `[Trait("Story","S-XX-NN")]`. Isolation tests also `[Trait("Category","Isolation")]`.
- Integration tests: `WebApplicationFactory<Program>` + Testcontainers `MsSqlContainer` (one per collection),
  Respawn to reset data. Use the `TestTenants` fixture that seeds **Tenant A** and **Tenant B** with users per role.
- For every endpoint on tenant data, add isolation tests: tenant B user gets **404** for read/update/delete of
  tenant A resources and never sees them in list/search results.
- Authorization tests: anonymous → 401; insufficient role → 403 (within own tenant).
- AI features: unit tests use a fake `IAiGateway`; quality is measured by `evals/`, not unit tests.
- Architecture tests (NetArchTest): layer dependencies; `ITenantOwned` on tenant entities; no Azure OpenAI SDK
  outside `Infrastructure/Ai`; no `IgnoreQueryFilters` outside `Infrastructure/Admin`.
- E2E (`tests/e2e`, Playwright): one spec per PRD journey; run with `--trace off` unless debugging.
- Never delete or weaken a failing assertion to make CI pass — fix the code or ask.
