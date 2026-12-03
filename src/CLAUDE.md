# Backend conventions (src/)

- .NET 10, C# latest, `<Nullable>enable</Nullable>`, `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`,
  file-scoped namespaces, primary constructors where they help, `sealed` by default.
- **Vertical slice per use case**: `Api/Features/<Area>/<UseCase>/` contains `Endpoint.cs`
  (maps route + auth policy), `Request.cs`/`Response.cs` (records), `Handler.cs`, `Validator.cs`.
  Register endpoints via an `IEndpointGroup` per area (`Features/<Area>/<Area>EndpointGroup.cs`), discovered by
  `MapEndpointGroups` under `/api/v1`. Reference slice: `Features/Platform/Ping`.
- Handlers take `CancellationToken` and pass it everywhere. No `.Result`/`.Wait()`.
- Errors: return `TypedResults` / problem+json (`Results.Problem`, `ValidationProblem`). Not found across
  tenants = 404. Optimistic concurrency via `RowVersion` → ETag / `If-Match` → 412 on mismatch.
- EF Core: configurations in `Infrastructure/Persistence/Configurations/*Configuration.cs`; migrations named
  `<Timestamp>_<StoryId>_<Name>`; reads use `AsNoTracking()` and projections; lists are paginated (cursor).
- Tenancy: inject `ITenantContext`; never accept `TenantId` from request bodies or routes.
- Options pattern (`IOptions<T>` + `ValidateOnStart`) for config; secrets only from Key Vault via managed identity.
  Required settings have **no default in `appsettings.json`**; local defaults go in `appsettings.Development.json`, so a
  misconfigured stamp fails at startup instead of running with a dev value.
- Host filtering: `AllowedHosts` is `*` only in `appsettings.Development.json`; each stamp sets its real hostnames.
- Never return build metadata (commit SHA) from anonymous endpoints; use `AppVersion.Current`.
- Logging: structured (`LoggerMessage` source generators), include `TenantId`, never log PII or prompt text.
- AI: only via `IAiGateway` (see `prompts/CLAUDE.md`).
- Public API changes: update OpenAPI (built-in `Microsoft.AspNetCore.OpenApi`) and regenerate the Angular client.
