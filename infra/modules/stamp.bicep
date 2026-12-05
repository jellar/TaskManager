// Shared resources of one regional stamp (S-01-08). Apps (Container Apps, Static Web App) arrive in S-01-09,
// alerts and the workbook in S-01-10, AI resources in PRD-08 and AI Search in PRD-11.
// No keys or connection strings anywhere: every service-to-service call uses a managed identity + RBAC.
param location string
param environmentName string
param environmentType string
param sqlSkuName string
param tags object

var envCode = { dev: 'dev', staging: 'stg', production: 'prd' }[environmentType]
var regionCode = { westeurope: 'weu', northeurope: 'neu', uksouth: 'uks', ukwest: 'ukw' }[location]
var suffix = take(uniqueString(subscription().id, environmentName, location), 5)
var baseName = 'tm-${envCode}-${regionCode}'

// Allowed regions with availability zones (learn.microsoft.com/azure/reliability/regions-list). UK West has none,
// so zone-redundant SKUs (Storage ZRS) cannot be created there; it falls back to locally redundant storage.
var zoneRegions = ['westeurope', 'northeurope', 'uksouth']
var hasZones = contains(zoneRegions, location)

// --- Monitoring -----------------------------------------------------------------------------------
module logs 'br/public:avm/res/operational-insights/workspace:0.16.2' = {
  name: 'stamp-logs'
  params: {
    name: 'log-${baseName}'
    location: location
    tags: tags
    dataRetention: 30
  }
}

module appInsights 'br/public:avm/res/insights/component:0.8.0' = {
  name: 'stamp-appinsights'
  params: {
    name: 'appi-${baseName}'
    location: location
    tags: tags
    workspaceResourceId: logs.outputs.resourceId
    applicationType: 'web'
  }
}

var diagnostics = [{ workspaceResourceId: logs.outputs.resourceId }]

// --- Identities -----------------------------------------------------------------------------------
module apiIdentity 'br/public:avm/res/managed-identity/user-assigned-identity:0.6.0' = {
  name: 'stamp-id-api'
  params: { name: 'id-api-${baseName}', location: location, tags: tags }
}

module workerIdentity 'br/public:avm/res/managed-identity/user-assigned-identity:0.6.0' = {
  name: 'stamp-id-worker'
  params: { name: 'id-worker-${baseName}', location: location, tags: tags }
}

// The only principal with DDL rights: SQL Entra admin, used by the migrator (design §6, S-01-09).
module migratorIdentity 'br/public:avm/res/managed-identity/user-assigned-identity:0.6.0' = {
  name: 'stamp-id-migrator'
  params: { name: 'id-migrator-${baseName}', location: location, tags: tags }
}

// --- Secrets, images, hosting -----------------------------------------------------------------------
module keyVault 'br/public:avm/res/key-vault/vault:0.15.0' = {
  name: 'stamp-keyvault'
  params: {
    name: 'kv-${baseName}-${suffix}'
    location: location
    tags: tags
    sku: 'standard'
    enableRbacAuthorization: true
    enablePurgeProtection: true
    softDeleteRetentionInDays: 90
    diagnosticSettings: diagnostics
    roleAssignments: [
      {
        principalId: apiIdentity.outputs.principalId
        principalType: 'ServicePrincipal'
        roleDefinitionIdOrName: 'Key Vault Secrets User'
      }
      {
        principalId: workerIdentity.outputs.principalId
        principalType: 'ServicePrincipal'
        roleDefinitionIdOrName: 'Key Vault Secrets User'
      }
    ]
  }
}

module registry 'br/public:avm/res/container-registry/registry:0.13.3' = {
  name: 'stamp-registry'
  params: {
    name: replace('cr${baseName}${suffix}', '-', '')
    location: location
    tags: tags
    acrSku: 'Basic'
    acrAdminUserEnabled: false
    diagnosticSettings: diagnostics
    roleAssignments: [
      {
        principalId: apiIdentity.outputs.principalId
        principalType: 'ServicePrincipal'
        roleDefinitionIdOrName: 'AcrPull'
      }
      {
        principalId: workerIdentity.outputs.principalId
        principalType: 'ServicePrincipal'
        roleDefinitionIdOrName: 'AcrPull'
      }
    ]
  }
}

module containerAppsEnvironment 'br/public:avm/res/app/managed-environment:0.17.1' = {
  name: 'stamp-containerapps-env'
  params: {
    name: 'cae-${baseName}'
    location: location
    tags: tags
    // Workspace by resource ID: the module resolves access itself, so no shared key passes through this template.
    appLogsConfiguration: {
      destination: 'log-analytics'
      logAnalyticsWorkspaceResourceId: logs.outputs.resourceId
    }
    workloadProfiles: [{ name: 'Consumption', workloadProfileType: 'Consumption' }]
    zoneRedundant: false
    publicNetworkAccess: 'Enabled'
  }
}

// --- Data -------------------------------------------------------------------------------------------
module sql 'br/public:avm/res/sql/server:0.23.2' = {
  name: 'stamp-sql'
  params: {
    name: 'sql-${baseName}-${suffix}'
    location: location
    tags: tags
    administrators: {
      azureADOnlyAuthentication: true
      login: 'id-migrator-${baseName}'
      sid: migratorIdentity.outputs.principalId
      principalType: 'Application'
      tenantId: tenant().tenantId
    }
    minimalTlsVersion: '1.2'
    // Staging: public endpoint with Entra-only auth and the "Allow Azure services" rule; private endpoints before
    // PRD-13 (design decision 6, risk R3).
    publicNetworkAccess: 'Enabled'
    firewallRules: [{ name: 'AllowAllWindowsAzureIps', startIpAddress: '0.0.0.0', endIpAddress: '0.0.0.0' }]
    databases: [
      {
        name: 'taskmanager'
        sku: { name: sqlSkuName, tier: 'GeneralPurpose' }
        autoPauseDelay: environmentType == 'production' ? -1 : 60
        minCapacity: '0.5'
        availabilityZone: -1 // no zone pinning
        zoneRedundant: false
        diagnosticSettings: diagnostics
      }
    ]
  }
}

module storage 'br/public:avm/res/storage/storage-account:0.33.3' = {
  name: 'stamp-storage'
  params: {
    name: replace('st${baseName}${suffix}', '-', '')
    location: location
    tags: tags
    kind: 'StorageV2'
    skuName: hasZones ? 'Standard_ZRS' : 'Standard_LRS'
    allowSharedKeyAccess: false
    allowBlobPublicAccess: false
    defaultToOAuthAuthentication: true
    minimumTlsVersion: 'TLS1_2'
    diagnosticSettings: diagnostics
    roleAssignments: [
      {
        principalId: apiIdentity.outputs.principalId
        principalType: 'ServicePrincipal'
        roleDefinitionIdOrName: 'Storage Blob Data Contributor'
      }
    ]
  }
}

module serviceBus 'br/public:avm/res/service-bus/namespace:0.17.2' = {
  name: 'stamp-servicebus'
  params: {
    name: 'sbns-${baseName}-${suffix}'
    location: location
    tags: tags
    skuObject: { name: 'Standard' }
    disableLocalAuth: true
    minimumTlsVersion: '1.2'
    topics: [{ name: 'domain-events' }]
    diagnosticSettings: diagnostics
    roleAssignments: [
      {
        principalId: apiIdentity.outputs.principalId
        principalType: 'ServicePrincipal'
        roleDefinitionIdOrName: 'Azure Service Bus Data Sender'
      }
      {
        principalId: workerIdentity.outputs.principalId
        principalType: 'ServicePrincipal'
        roleDefinitionIdOrName: 'Azure Service Bus Data Sender'
      }
      {
        principalId: workerIdentity.outputs.principalId
        principalType: 'ServicePrincipal'
        roleDefinitionIdOrName: 'Azure Service Bus Data Receiver'
      }
    ]
  }
}

// --- Outputs: names, endpoints and client IDs only ----------------------------------------------------
output registryName string = registry.outputs.name
output registryLoginServer string = registry.outputs.loginServer
output containerAppsEnvironmentName string = containerAppsEnvironment.outputs.name
output keyVaultUri string = keyVault.outputs.uri
output sqlServerFqdn string = sql.outputs.fullyQualifiedDomainName
output sqlDatabaseName string = 'taskmanager'
output storageBlobEndpoint string = storage.outputs.primaryBlobEndpoint
output serviceBusFqdn string = '${serviceBus.outputs.name}.servicebus.windows.net'
output apiIdentityClientId string = apiIdentity.outputs.clientId
output workerIdentityClientId string = workerIdentity.outputs.clientId
output migratorIdentityClientId string = migratorIdentity.outputs.clientId
