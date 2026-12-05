# Infrastructure conventions (infra/)

- Bicep only, via Azure Verified Modules (AVM) where available; `main.bicep` composes `modules/*.bicep`.
- One stamp per region; `main.bicep` is subscription-scoped. Parameter values come from the azd environment
  (`.azure/<env>/.env`, git-ignored) through `main.parameters.json` — never commit environment-specific values.
- Allowed regions: `westeurope`, `northeurope` (EU DR), `uksouth`, `ukwest` (UK DR). Nothing else.
- Managed identities + RBAC for every service-to-service call; no keys or connection strings in outputs.
- Azure OpenAI deployments: `Standard` (regional) SKU only — never `GlobalStandard` (residency).
- Tags on every resource: `app=taskmanager`, `env`, `region`, `costCenter`.
- Diagnostics to the stamp's Log Analytics workspace; 30-day retention.
- Validate with `bicep build`/`bicep lint` and the policy tests (`node --test "infra/tests/*.test.mjs"`), then
  `azd provision --preview` before proposing changes. Every new guarantee (no keys, residency, RBAC) gets a policy test.
- Pin AVM module versions; check MCR for the latest (`/v2/bicep/avm/res/<path>/tags/list`) when adding a module.
- Role assignments over deploy-time values (identity principal IDs) are written out explicitly — Bicep cannot loop over them.
