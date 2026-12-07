// Worker container app (S-01-09). Deployed by `azd deploy worker` with worker.parameters.json (one revision for
// configuration + image). No ingress: Container Apps probes reach the health endpoints inside the environment.

@description('Image pushed by azd (SERVICE_WORKER_IMAGE_NAME).')
param imageName string
param containerAppsEnvironmentName string
param registryEndpoint string
param workerAppName string
param workerIdentityName string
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

var tags = union(resourceGroup().tags, { 'azd-service-name': 'worker' })

resource environment 'Microsoft.App/managedEnvironments@2025-01-01' existing = {
  name: containerAppsEnvironmentName
}

resource workerIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' existing = {
  name: workerIdentityName
}

var probeHeaders = [{ name: 'Host', value: 'localhost' }]

resource worker 'Microsoft.App/containerApps@2025-01-01' = {
  name: workerAppName
  location: location
  tags: tags
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: { '${workerIdentity.id}': {} }
  }
  properties: {
    environmentId: environment.id
    workloadProfileName: 'Consumption'
    configuration: {
      activeRevisionsMode: 'Single'
      registries: [{ server: registryEndpoint, identity: workerIdentity.id }]
      identitySettings: [{ identity: workerIdentity.id, lifecycle: 'Main' }]
    }
    template: {
      containers: [
        {
          name: 'worker'
          image: imageName
          resources: { cpu: json('0.25'), memory: '0.5Gi' }
          env: [
            { name: 'AZURE_CLIENT_ID', value: workerIdentity.properties.clientId }
            {
              name: 'ConnectionStrings__taskmanager'
              value: 'Server=tcp:${sqlServerFqdn},1433;Database=${sqlDatabaseName};Encrypt=True;Authentication=Active Directory Managed Identity;User Id=${workerIdentity.properties.clientId}'
            }
            { name: 'Stamp__Region', value: location }
            { name: 'AllowedHosts', value: 'localhost' }
            // Telemetry (S-01-10): the connection string identifies the component; ingestion needs the identity's token.
            { name: 'APPLICATIONINSIGHTS_CONNECTION_STRING', value: appInsights.properties.ConnectionString }
            { name: 'OTEL_SERVICE_NAME', value: 'taskmanager-worker' }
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
      // Background work must keep running without traffic.
      scale: { minReplicas: 1, maxReplicas: 1 }
    }
  }
}
