# Backend conventions (src/)

- .NET 10, C# latest, `<Nullable>enable</Nullable>`, `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`,
  file-scoped namespaces, primary constructors where they help, `sealed` by default.
- **Vertical slice per use case**: `Api/Features/<Area>/<UseCase>/` contains `Endpoint.cs`
  (maps route + auth policy), `Request.cs`/`Response.cs` (records), `Handler.cs`, `Validator.cs`.
  Register endpoints via an `IEndpointGroup` per area; route prefix `/api/v1`.
- Handlers take `CancellationToken` and pass it everywhere. No `.Result`/`.Wait()`.
- Errors: return `TypedResults` / problem+json (`Results.Problem`, `ValidationProblem`). Not found across
  tenants = 404. Optimistic concurrency via `RowVersion` → ETag / `If-Match` → 412 on mismatch.
- EF Core: configurations in `Infrastructure/Persistence/Configurations/*Configuration.cs`; migrations named
  `<Timestamp>_<StoryId>_<Name>`; reads use `AsNoTracking()` and projections; lists are paginated (cursor).
- Tenancy: inject `ITenantContext`; never accept `TenantId` from request bodies or routes.
- Options pattern (`IOptions<T>` + `ValidateOnStart`) for config; secrets only from Key Vault via managed identity.
- Logging: structured (`LoggerMessage` source generators), include `TenantId`, never log PII or prompt text.
- AI: only via `IAiGateway` (see `prompts/CLAUDE.md`).
- Public API changes: update OpenAPI (built-in `Microsoft.AspNetCore.OpenApi`) and regenerate the Angular client.
