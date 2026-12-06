# infra/

Bicep for one **regional stamp** (ADR-0003), deployed with the Azure Developer CLI (`azure.yaml` at the repo root).
Rules: `infra/CLAUDE.md`.

| File | What |
| --- | --- |
| `main.bicep` | Subscription scope: creates `rg-taskmanager-<env>-<region>` and the stamp |
| `modules/stamp.bicep` | Stamp resources via Azure Verified Modules (pinned versions) |
| `main.parameters.json` | Maps azd environment values to parameters (no environment-specific values committed) |
| `tests/stamp.test.mjs` | Policy tests on the compiled template (residency, no keys, RBAC, tags, diagnostics) |

## What a stamp contains (S-01-08)

Log Analytics (30 days) + App Insights · Key Vault (RBAC, purge protection) · Container Registry (no admin user) ·
Container Apps environment (Consumption) · identities `id-api`, `id-worker`, `id-migrator` · Azure SQL (Entra-only,
`id-migrator` is admin) with serverless database `taskmanager` · Storage (no shared keys, no public blobs) ·
Service Bus Standard (no SAS, topic `domain-events`). Apps come in S-01-09, alerts/workbook in S-01-10.

## Validate locally (no Azure access needed)

```bash
bicep build infra/main.bicep --stdout > /dev/null   # or: az bicep build --file infra/main.bicep --stdout
bicep lint infra/main.bicep
node --test "infra/tests/*.test.mjs"                # BICEP=<path> if bicep is not on PATH
```

## Preview and provision (needs an Azure subscription)

```bash
azd auth login
azd env new tm-staging-northeurope --location northeurope --subscription <subscription-id>
azd env set TM_ENVIRONMENT_TYPE staging          # dev | staging | production (default staging)
azd provision --preview                           # what-if: review before creating anything
azd provision
```

Optional azd values: `TM_COST_CENTER` (tag, default `taskmanager`), `TM_SQL_SKU` (default `GP_S_Gen5_2`).
GitHub OIDC for `deploy.yml` is set up in S-01-09.

### Troubleshooting

- `RequestDisallowedByAzure ... The selected region is currently not accepting new customers`: the region has no
  capacity for your subscription (seen for `westeurope` on a new pay-as-you-go subscription). Nothing was created.
  Create an environment in another allowed region (`northeurope`, `uksouth`, `ukwest`), or file a *Region access*
  support request in the Azure portal.
- `MissingSubscriptionRegistration`: register the resource providers once with
  `az provider register --namespace <Microsoft.App|Microsoft.Sql|...>`.
- `azd` keeps environments in `.azure/` (git-ignored). `azd config set auth.useAzCliAuth true` reuses an `az login`.
