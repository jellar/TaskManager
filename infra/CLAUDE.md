# Infrastructure conventions (infra/)

- Bicep only, via Azure Verified Modules (AVM) where available; `main.bicep` composes `modules/*.bicep`.
- One stamp per region; parameters in `parameters/<env>-<region>.bicepparam`. `prod*` files are human-edited only.
- Allowed regions: `westeurope`, `northeurope` (EU DR), `uksouth`, `ukwest` (UK DR). Nothing else.
- Managed identities + RBAC for every service-to-service call; no keys or connection strings in outputs.
- Azure OpenAI deployments: `Standard` (regional) SKU only — never `GlobalStandard` (residency).
- Tags on every resource: `app=taskmanager`, `env`, `region`, `costCenter`.
- Diagnostics to the stamp's Log Analytics workspace; 30-day retention.
- Validate with `az bicep build` and `azd provision --preview` before proposing changes.
