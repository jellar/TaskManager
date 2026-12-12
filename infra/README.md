# infra/

Bicep for one **regional stamp** (ADR-0003), deployed with the Azure Developer CLI (`azure.yaml` at the repo root).
Rules: `infra/CLAUDE.md`.

| File | What |
| --- | --- |
| `main.bicep` | Subscription scope: creates `rg-taskmanager-<env>-<region>` and the stamp |
| `modules/stamp.bicep` | Stamp resources via Azure Verified Modules (pinned versions) |
| `modules/alerts.bicep`, `modules/workbook.bicep` | 5xx alert and operator workbook (S-01-10) |
| `app/<service>.bicep` | Container app per service, deployed by `azd deploy` (S-01-09) |
| `main.parameters.json` | Maps azd environment values to parameters (no environment-specific values committed) |
| `tests/*.test.mjs` | Policy tests on the compiled templates (residency, no keys, RBAC, tags, diagnostics, telemetry) |

## What a stamp contains (S-01-08)

Log Analytics (30 days) + App Insights · Key Vault (RBAC, purge protection) · Container Registry (no admin user) ·
Container Apps environment (Consumption) · identities `id-api`, `id-worker`, `id-migrator` · Azure SQL (Entra-only,
`id-migrator` is admin) with serverless database `taskmanager` · Storage (no shared keys, no public blobs) ·
Service Bus Standard (no SAS, topic `domain-events`). Apps come in S-01-09.

Observability (S-01-10): App Insights accepts only Entra-authenticated telemetry (`id-api` and `id-worker` are
Monitoring Metrics Publisher) and masks client IPs. Workbook **TaskManager tm-`env`-`region`** (for example `TaskManager tm-stg-neu`) (portal → Monitor →
Workbooks, or the App Insights resource → Workbooks) shows requests/min, p50/p95 latency and 5xx rate per service
(`taskmanager-api`, `taskmanager-worker`). The alert fires when a service's 5xx rate is above 2% over 5 minutes.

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
azd env set ALERT_EMAIL <operator email>          # 5xx alert notifications; leave unset for none
azd provision --preview                           # what-if: review before creating anything
azd provision
```

Optional azd values: `TM_COST_CENTER` (tag, default `taskmanager`), `TM_SQL_SKU` (default `GP_S_Gen5_2`).
`azd provision` creates role assignments, so it needs **Owner**, or **Contributor** plus a conditioned
**Role Based Access Control Administrator** (see the OIDC steps below), on the subscription.

## Deploy the apps (S-01-09)

Needs Docker running locally (azd builds the images on your machine).

```bash
azd deploy                                        # api, worker and web: build, push to the stamp registry, deploy
curl -s "$(azd env get-value API_BASE_URL)/health/ready"
azd env get-value WEB_BASE_URL                    # open it: the Home page shows "API status: ok"
```

For each service azd pushes the image and then deploys `infra/app/<service>.bicep` with `<service>.parameters.json`
(values come from the `azd provision` outputs), so the app's settings and image change in one revision. The API
revision first runs the migrator init container (EF migrations + database users for the app identities); if it fails,
the revision does not start and the previous one keeps serving. Logs:
`az containerapp logs show -n "$(azd env get-value API_APP_NAME)" -g "$(azd env get-value AZURE_RESOURCE_GROUP)" --container migrator --type console`.

`azd up` runs `azd provision` and `azd deploy` together.

## GitHub Actions deployment (`deploy.yml`, OIDC)

`deploy.yml` signs in to Azure with a federated credential: no client secret exists anywhere. One Entra app per GitHub
environment. Run once per environment (staging shown) with the Azure CLI, signed in as an Owner of the subscription:

```bash
SUBSCRIPTION_ID=$(az account show --query id -o tsv)
TENANT_ID=$(az account show --query tenantId -o tsv)
CLIENT_ID=$(az ad app create --display-name taskmanager-deploy-staging --query appId -o tsv)
az ad sp create --id "$CLIENT_ID"
az ad app federated-credential create --id "$CLIENT_ID" --parameters '{
  "name": "github-environment-staging",
  "issuer": "https://token.actions.githubusercontent.com",
  "subject": "repo:<owner>/<repo>:environment:staging",
  "audiences": ["api://AzureADTokenExchange"]
}'
az role assignment create --assignee "$CLIENT_ID" --role Contributor --scope "/subscriptions/$SUBSCRIPTION_ID"

# Role assignments: only the data-plane roles the stamp grants, only to service principals (managed identities).
# Keep this list in step with roleDefinitionIdOrName in modules/stamp.bicep (a policy test checks it).
# The condition uses NOT rather than "!", so bash/zsh history expansion cannot mangle it when pasted.
ROLES=""
for role in "AcrPull" "Key Vault Secrets User" "Storage Blob Data Contributor" \
            "Azure Service Bus Data Sender" "Azure Service Bus Data Receiver" "Monitoring Metrics Publisher"; do
  id=$(az role definition list --name "$role" --query '[0].name' -o tsv)
  if [ -z "$id" ]; then echo "Role not found: $role - stop here" >&2; ROLES="MISSING"; break; fi
  ROLES="$ROLES${ROLES:+, }$id"
done
CONDITION="((NOT (ActionMatches{'Microsoft.Authorization/roleAssignments/write'})) OR \
(@Request[Microsoft.Authorization/roleAssignments:RoleDefinitionId] ForAnyOfAnyValues:GuidEquals {$ROLES} AND \
@Request[Microsoft.Authorization/roleAssignments:PrincipalType] ForAnyOfAnyValues:StringEqualsIgnoreCase {'ServicePrincipal'})) \
AND ((NOT (ActionMatches{'Microsoft.Authorization/roleAssignments/delete'})) OR \
(@Resource[Microsoft.Authorization/roleAssignments:RoleDefinitionId] ForAnyOfAnyValues:GuidEquals {$ROLES} AND \
@Resource[Microsoft.Authorization/roleAssignments:PrincipalType] ForAnyOfAnyValues:StringEqualsIgnoreCase {'ServicePrincipal'}))"
az role assignment create --assignee "$CLIENT_ID" --role "Role Based Access Control Administrator" \
  --scope "/subscriptions/$SUBSCRIPTION_ID" --condition "$CONDITION" --condition-version "2.0"
```

Replace `<owner>/<repo>` with the GitHub repository (case as shown on GitHub). The subject must name the **environment**
because the deploy job declares `environment:`; a branch subject would not match. Subscription scope is needed because
`main.bicep` creates the resource group, so the subscription **must** be dedicated to this environment: Contributor
there reaches everything in it. Role management is *Role Based Access Control Administrator* with a condition, not
User Access Administrator (which amounts to Owner): the principal can only add or remove the six data-plane roles above,
and only for service principals, so it cannot grant itself or anyone else more. Contributor can push images to the
registry, so no AcrPush assignment is needed. In the GitHub environment settings, limit deployment branches to `main`.
Narrow further before production (PRD-13).

Then create the GitHub environment and its secrets (repository Settings → Environments → `staging`, or with `gh`):

```bash
gh secret set AZURE_CLIENT_ID --env staging --body "$CLIENT_ID"
gh secret set AZURE_TENANT_ID --env staging --body "$TENANT_ID"
gh secret set AZURE_SUBSCRIPTION_ID --env staging --body "$SUBSCRIPTION_ID"
gh variable set ALERT_EMAIL --env staging --body "<operator email>"   # optional: 5xx alert recipient; unset = none
```

`azd pipeline config --provider github --auth-type federated` can do the same, but it creates branch and pull-request
subjects and repository variables, while `deploy.yml` uses environment secrets; the manual steps above match it exactly.
For `production`, repeat with `staging` replaced and add yourself as a required reviewer on the environment.

Run it: Actions → Deploy → Run workflow → `staging`, `northeurope`, then the action:
- `preview` (default): `azd provision --preview`, a what-if that changes nothing. Read the plan in the job log first.
- `deploy`: `azd up` (provision, then build and deploy the apps).

The workflow derives `TM_ENVIRONMENT_TYPE` from the environment input, so a `production` run is named and tagged
`production`. It takes `ALERT_EMAIL` from the GitHub environment variable. A `production` run, preview included, waits
for the environment's required reviewer.

### Troubleshooting

- `RequestDisallowedByAzure ... The selected region is currently not accepting new customers`: the region has no
  capacity for your subscription (seen for `westeurope` on a new pay-as-you-go subscription). Nothing was created.
  Create an environment in another allowed region (`northeurope`, `uksouth`, `ukwest`), or file a *Region access*
  support request in the Azure portal.
- `MissingSubscriptionRegistration`: register the resource providers once with
  `az provider register --namespace <Microsoft.App|Microsoft.Sql|...>`.
- `azd` keeps environments in `.azure/` (git-ignored). `azd config set auth.useAzCliAuth true` reuses an `az login`.
- API revision stuck in *Activating* / *Failed*: read the `migrator` init container logs (command above). `Login failed for
  user '<token-identified principal>'` means the identity has no database user or the SQL Entra admin is wrong.
- No telemetry in App Insights: the role assignment can take a few minutes after the first provision. The exporter
  reports its own failures through an EventSource, not the app logs. To see them, put an `OTEL_DIAGNOSTICS.json`
  (`{"LogDirectory": "/tmp", "FileSize": 1024, "LogLevel": "Warning"}`) in the app's working directory (`/app`), or run
  the image locally with the same settings. In those logs, 403 means the identity lacks Monitoring Metrics Publisher and
  400/401 means no credential (`AZURE_CLIENT_ID` missing on the container app).
- `azd provision` fails with `AuthorizationFailed` on a *Monitoring Metrics Publisher* role assignment: the deploy
  principal was set up before S-01-10 and its condition lists five roles. As an Owner, in a new shell, find the
  existing app and remove the old grant (this does **not** create a new app):

  ```bash
  SUBSCRIPTION_ID=$(az account show --query id -o tsv)
  CLIENT_ID=$(az ad app list --display-name taskmanager-deploy-staging --query '[0].appId' -o tsv)
  az role assignment delete --assignee "$CLIENT_ID" --role "Role Based Access Control Administrator" \
    --scope "/subscriptions/$SUBSCRIPTION_ID"
  ```

  Then paste the setup block above from `ROLES=""` to the end (the role loop, `CONDITION` and the *Role Based Access
  Control Administrator* create command). Skip the lines before it: they create a new app.
- `400 Bad Request` from the API on its own URL: `AllowedHosts` does not contain that host (set from the app name and the
  environment's default domain in `infra/app/api.bicep`).
