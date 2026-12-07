# Infrastructure conventions (infra/)

- Bicep only, via Azure Verified Modules (AVM) where available; `main.bicep` composes `modules/*.bicep`.
- Apps deploy per service with `azd deploy` from `app/<service>.bicep` + `app/<service>.parameters.json` (S-01-09,
  azd revision-based deployment: configuration and image in one revision). Declare the `Microsoft.App/containerApps`
  resource directly there (azd finds it among the deployment's top-level resources), reference stamp resources with
  `existing`, and take every parameter from a `main.bicep` output or `SERVICE_<NAME>_IMAGE_NAME`.
- .NET container probes send `Host: localhost` (host filtering); app env holds no secrets — SQL uses
  `Authentication=Active Directory Managed Identity;User Id=<client id>`.
- Every identity on a container app gets `identitySettings` with the narrowest lifecycle (`Init`, `Main`, `None` for
  pull-only); the SQL admin identity is never available to a main container.
- Azure SQL identifies service principals and managed identities by **client ID** (Entra admin `sid`, `CREATE USER … WITH SID`).
- One stamp per region; `main.bicep` is subscription-scoped. Parameter values come from the azd environment
  (`.azure/<env>/.env`, git-ignored) through `main.parameters.json` — never commit environment-specific values.
- Allowed regions: `westeurope`, `northeurope` (EU DR), `uksouth`, `ukwest` (UK DR). Nothing else.
- Managed identities + RBAC for every service-to-service call; no keys or connection strings in outputs.
- Azure OpenAI deployments: `Standard` (regional) SKU only — never `GlobalStandard` (residency).
- Tags on every resource: `app=taskmanager`, `env`, `region`, `costCenter`.
- Diagnostics to the stamp's Log Analytics workspace; 30-day retention.
- App Insights: `disableLocalAuth: true` (apps publish with their identity + Monitoring Metrics Publisher), IP masking on;
  apps read its connection string from an `existing` reference, never from an output. A new role the stamp grants must
  also go into the deploy principal's condition in `README.md` (policy test).
- Validate with `bicep build`/`bicep lint` and the policy tests (`node --test "infra/tests/*.test.mjs"`), then
  `azd provision --preview` before proposing changes. Every new guarantee (no keys, residency, RBAC) gets a policy test.
- Pin AVM module versions; check MCR for the latest (`/v2/bicep/avm/res/<path>/tags/list`) when adding a module.
- Role assignments over deploy-time values (identity principal IDs) are written out explicitly — Bicep cannot loop over them.
