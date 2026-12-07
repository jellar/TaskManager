// API container app (S-01-09). Deployed by `azd deploy api` with api.parameters.json: configuration and image ship as
// one revision (azd "revision-based" strategy). The app is a direct resource, not an AVM module, because azd finds the
// deployed app among the template's top-level resources.
//
// The migrator init container (same image) applies migrations and ensures database users under the migrator identity
// (SQL Entra admin), which identitySettings exposes to the init container only. If it fails, the revision never starts and the previous revision keeps serving (design §6).

@description('Image pushed by azd (SERVICE_API_IMAGE_NAME).')
param imageName string
param containerAppsEnvironmentName string
param registryEndpoint string
param apiAppName string
param webAppName string
param apiIdentityName string
param workerIdentityName string
param migratorIdentityName string
param sqlServerFqdn string
param sqlDatabaseName string
@description('Stamp Application Insights component (S-01-10).')
param appInsightsName string

var location = resourceGroup().location

// Telemetry (S-01-10): the connection string is read from the stamp component here, never passed through outputs
// (local auth is disabled, so it identifies the resource but cannot ingest without the app identity's token).
resource appInsights 'Microsoft.Insights/components@2020-02-02' existing = {
  name: appInsightsName
}

var tags = union(resourceGroup().tags, { 'azd-service-name': 'api' })

resource environment 'Microsoft.App/managedEnvironments@2025-01-01' existing = {
  name: containerAppsEnvironmentName
}

resource apiIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' existing = {
  name: apiIdentityName
}

resource workerIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' existing = {
  name: workerIdentityName
}

resource migratorIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' existing = {
  name: migratorIdentityName
}

var apiHost = '${apiAppName}.${environment.properties.defaultDomain}'
var webOrigin = 'https://${webAppName}.${environment.properties.defaultDomain}'

// Passwordless: SqlClient gets a token for the given user-assigned identity. Not a secret, so a plain env value.
var sqlConnectionPrefix = 'Server=tcp:${sqlServerFqdn},1433;Database=${sqlDatabaseName};Encrypt=True;Authentication=Active Directory Managed Identity;User Id='

// Probes hit the container directly; host filtering only allows the ingress host and localhost (S-01-01 review).
var probeHeaders = [{ name: 'Host', value: 'localhost' }]

resource api 'Microsoft.App/containerApps@2025-01-01' = {
  name: apiAppName
  location: location
  tags: tags
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: {
      '${apiIdentity.id}': {}
      '${migratorIdentity.id}': {}
    }
  }
  properties: {
    environmentId: environment.id
    workloadProfileName: 'Consumption'
    configuration: {
      activeRevisionsMode: 'Single'
      ingress: {
        external: true
        targetPort: 8080
        transport: 'auto'
        allowInsecure: false
      }
      registries: [{ server: registryEndpoint, identity: apiIdentity.id }]
      // Each identity only where it is needed: the migrator (SQL Entra admin, DDL) is visible to the init container
      // only, so the internet-facing api container can never get a database-owner token (S-01-09 security review).
      identitySettings: [
        { identity: migratorIdentity.id, lifecycle: 'Init' }
        { identity: apiIdentity.id, lifecycle: 'Main' }
      ]
    }
    template: {
      initContainers: [
        {
          name: 'migrator'
          image: imageName
          command: ['dotnet', '/app/migrator/TaskManager.Migrator.dll']
          resources: { cpu: json('0.25'), memory: '0.5Gi' }
          env: [
            { name: 'AZURE_CLIENT_ID', value: migratorIdentity.properties.clientId }
            { name: 'ConnectionStrings__taskmanager', value: '${sqlConnectionPrefix}${migratorIdentity.properties.clientId}' }
            { name: 'Migrator__Principals__0__Name', value: apiIdentityName }
            { name: 'Migrator__Principals__0__ClientId', value: apiIdentity.properties.clientId }
            { name: 'Migrator__Principals__0__Roles__0', value: 'db_datareader' }
            { name: 'Migrator__Principals__0__Roles__1', value: 'db_datawriter' }
            { name: 'Migrator__Principals__1__Name', value: workerIdentityName }
            { name: 'Migrator__Principals__1__ClientId', value: workerIdentity.properties.clientId }
            { name: 'Migrator__Principals__1__Roles__0', value: 'db_datareader' }
            { name: 'Migrator__Principals__1__Roles__1', value: 'db_datawriter' }
          ]
        }
      ]
      containers: [
        {
          name: 'api'
          image: imageName
          resources: { cpu: json('0.5'), memory: '1Gi' }
          env: [
            { name: 'AZURE_CLIENT_ID', value: apiIdentity.properties.clientId }
            { name: 'ConnectionStrings__taskmanager', value: '${sqlConnectionPrefix}${apiIdentity.properties.clientId}' }
            { name: 'Stamp__Region', value: location }
            { name: 'AllowedHosts', value: '${apiHost};localhost' }
            { name: 'Cors__AllowedOrigins__0', value: webOrigin }
            // Telemetry (S-01-10): the connection string identifies the component; ingestion needs the identity's token.
            { name: 'APPLICATIONINSIGHTS_CONNECTION_STRING', value: appInsights.properties.ConnectionString }
            { name: 'OTEL_SERVICE_NAME', value: 'taskmanager-api' }
            // The exporter's own usage metrics (statsbeat) go to a Microsoft endpoint outside the stamp; keep them off.
            { name: 'APPLICATIONINSIGHTS_STATSBEAT_DISABLED', value: 'true' }
          ]
          probes: [
            {
              type: 'Startup'
              httpGet: { path: '/health/live', port: 8080, httpHeaders: probeHeaders }
              periodSeconds: 5
              failureThreshold: 24
            }
            {
              type: 'Liveness'
              httpGet: { path: '/health/live', port: 8080, httpHeaders: probeHeaders }
              periodSeconds: 30
            }
            {
              type: 'Readiness'
              httpGet: { path: '/health/ready', port: 8080, httpHeaders: probeHeaders }
              periodSeconds: 10
              timeoutSeconds: 5
              failureThreshold: 3
            }
          ]
        }
      ]
      scale: { minReplicas: 1, maxReplicas: 3 }
    }
  }
}

output API_BASE_URL string = 'https://${api.properties.configuration.ingress.fqdn}'
