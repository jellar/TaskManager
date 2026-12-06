// SPA container app (S-01-09): unprivileged nginx serving the Angular build. Deployed by `azd deploy web` with
// web.parameters.json. The container writes config.json and the CSP from API_BASE_URL at start, so one image serves
// every stamp. Its identity can only pull images; it never touches data.

@description('Image pushed by azd (SERVICE_WEB_IMAGE_NAME).')
param imageName string
param containerAppsEnvironmentName string
param registryEndpoint string
param webAppName string
param apiAppName string
param webIdentityName string

var location = resourceGroup().location
var tags = union(resourceGroup().tags, { 'azd-service-name': 'web' })

resource environment 'Microsoft.App/managedEnvironments@2025-01-01' existing = {
  name: containerAppsEnvironmentName
}

resource webIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' existing = {
  name: webIdentityName
}

resource web 'Microsoft.App/containerApps@2025-01-01' = {
  name: webAppName
  location: location
  tags: tags
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: { '${webIdentity.id}': {} }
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
      registries: [{ server: registryEndpoint, identity: webIdentity.id }]
      // Image pull only: nginx never gets a token for this identity.
      identitySettings: [{ identity: webIdentity.id, lifecycle: 'None' }]
    }
    template: {
      containers: [
        {
          name: 'web'
          image: imageName
          resources: { cpu: json('0.25'), memory: '0.5Gi' }
          env: [
            { name: 'API_BASE_URL', value: 'https://${apiAppName}.${environment.properties.defaultDomain}' }
            { name: 'TM_REGION', value: location }
            { name: 'TM_ENVIRONMENT', value: resourceGroup().tags.env }
          ]
          probes: [
            {
              type: 'Liveness'
              httpGet: { path: '/healthz', port: 8080 }
              periodSeconds: 30
            }
            {
              type: 'Readiness'
              httpGet: { path: '/healthz', port: 8080 }
              periodSeconds: 10
            }
          ]
        }
      ]
      scale: { minReplicas: 1, maxReplicas: 2 }
    }
  }
}

output WEB_BASE_URL string = 'https://${web.properties.configuration.ingress.fqdn}'
