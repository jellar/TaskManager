// TaskManager regional stamp (S-01-08, ADR-0003). `azd provision` deploys this; `azd deploy` deploys the apps from
// infra/app/<service>.bicep with the values below (S-01-09).
targetScope = 'subscription'

@description('azd environment name, e.g. tm-staging-northeurope.')
@minLength(1)
@maxLength(64)
param environmentName string

@description('Stamp region. EU/UK only (NFR-01, infra/CLAUDE.md).')
@allowed(['westeurope', 'northeurope', 'uksouth', 'ukwest'])
param location string

@description('Environment type; selects naming and SKUs.')
@allowed(['dev', 'staging', 'production'])
param environmentType string = 'staging'

@description('Cost centre tag value.')
param costCenter string = 'taskmanager'

@description('Operator email for the 5xx alert (ALERT_EMAIL in the azd environment). Empty: no notification.')
param alertEmail string = ''

@description('Azure SQL database SKU (General Purpose serverless by default, approved default Q2).')
param sqlSkuName string = 'GP_S_Gen5_2'

var tags = {
  app: 'taskmanager'
  env: environmentType
  region: location
  costCenter: costCenter
  'azd-env-name': environmentName
}

resource resourceGroup 'Microsoft.Resources/resourceGroups@2024-11-01' = {
  name: 'rg-taskmanager-${environmentType}-${location}'
  location: location
  tags: tags
}

module stamp 'modules/stamp.bicep' = {
  name: 'stamp'
  scope: resourceGroup
  params: {
    location: location
    environmentName: environmentName
    environmentType: environmentType
    sqlSkuName: sqlSkuName
    tags: tags
    alertEmail: alertEmail
  }
}

// Names, endpoints and identity client IDs only — never keys or connection strings (AC6).
output AZURE_RESOURCE_GROUP string = resourceGroup.name
output AZURE_CONTAINER_REGISTRY_NAME string = stamp.outputs.registryName
output AZURE_CONTAINER_REGISTRY_ENDPOINT string = stamp.outputs.registryLoginServer
output AZURE_CONTAINER_APPS_ENVIRONMENT_NAME string = stamp.outputs.containerAppsEnvironmentName
output AZURE_KEY_VAULT_URI string = stamp.outputs.keyVaultUri
output SQL_SERVER_FQDN string = stamp.outputs.sqlServerFqdn
output SQL_DATABASE_NAME string = stamp.outputs.sqlDatabaseName
output STORAGE_BLOB_ENDPOINT string = stamp.outputs.storageBlobEndpoint
output SERVICE_BUS_FQDN string = stamp.outputs.serviceBusFqdn
output API_IDENTITY_CLIENT_ID string = stamp.outputs.apiIdentityClientId
output WORKER_IDENTITY_CLIENT_ID string = stamp.outputs.workerIdentityClientId
output MIGRATOR_IDENTITY_CLIENT_ID string = stamp.outputs.migratorIdentityClientId
// Inputs for the per-service deploy modules (infra/app/*.parameters.json) and the smoke test (S-01-09).
output APPLICATIONINSIGHTS_NAME string = stamp.outputs.appInsightsName
output API_IDENTITY_NAME string = stamp.outputs.apiIdentityName
output WORKER_IDENTITY_NAME string = stamp.outputs.workerIdentityName
output WEB_IDENTITY_NAME string = stamp.outputs.webIdentityName
output MIGRATOR_IDENTITY_NAME string = stamp.outputs.migratorIdentityName
output API_APP_NAME string = stamp.outputs.apiAppName
output WORKER_APP_NAME string = stamp.outputs.workerAppName
output WEB_APP_NAME string = stamp.outputs.webAppName
output API_BASE_URL string = stamp.outputs.apiBaseUrl
output WEB_BASE_URL string = stamp.outputs.webBaseUrl
