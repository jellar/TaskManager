// Operator workbook for the stamp (S-01-10 AC4): request rate, p50/p95 latency and failure rate per service
// (cloud_RoleName = OTEL_SERVICE_NAME). Stores only the workbook definition; queries run against App Insights.
param location string
param baseName string
param tags object

@description('Resource ID of the stamp Application Insights component.')
param appInsightsResourceId string

var perService = '| where cloud_RoleName startswith "taskmanager-"'

var queries = [
  {
    title: 'Requests per minute'
    query: 'requests ${perService}\n| summarize Requests = sum(itemCount) by bin(timestamp, 1m), cloud_RoleName'
    visualization: 'timechart'
  }
  {
    title: 'Latency p50 / p95 (ms)'
    query: 'requests ${perService}\n| summarize p50 = percentile(duration, 50), p95 = percentile(duration, 95) by bin(timestamp, 5m), cloud_RoleName'
    visualization: 'timechart'
  }
  {
    title: 'Failure rate (% 5xx)'
    query: 'requests ${perService}\n| summarize FailureRatePercent = 100.0 * sumif(itemCount, toint(resultCode) >= 500) / sum(itemCount) by bin(timestamp, 5m), cloud_RoleName'
    visualization: 'timechart'
  }
  {
    title: 'Per service'
    query: 'requests ${perService}\n| summarize Requests = sum(itemCount), p50 = percentile(duration, 50), p95 = percentile(duration, 95), FailureRatePercent = round(100.0 * sumif(itemCount, toint(resultCode) >= 500) / sum(itemCount), 2) by cloud_RoleName'
    visualization: 'table'
  }
]

var definition = {
  version: 'Notebook/1.0'
  // Opens on the stamp component when launched from Monitor > Workbooks, not only from the component itself.
  fallbackResourceIds: [appInsightsResourceId]
  items: concat(
    [
      {
        type: 9
        name: 'parameters'
        content: {
          version: 'KqlParameterItem/1.0'
          parameters: [
            {
              id: 'time-range'
              version: 'KqlParameterItem/1.0'
              name: 'TimeRange'
              type: 4
              isRequired: true
              value: { durationMs: 86400000 }
              typeSettings: { selectableValues: [{ durationMs: 3600000 }, { durationMs: 86400000 }, { durationMs: 604800000 }] }
            }
          ]
        }
      }
    ],
    map(queries, q => {
      type: 3
      name: q.title
      content: {
        version: 'KqlItem/1.0'
        title: q.title
        query: q.query
        queryType: 0
        resourceType: 'microsoft.insights/components'
        timeContextFromParameter: 'TimeRange'
        visualization: q.visualization
        size: 0
      }
    })
  )
}

resource workbook 'Microsoft.Insights/workbooks@2023-06-01' = {
  name: guid(resourceGroup().id, 'taskmanager-workbook')
  location: location
  tags: union(tags, { 'hidden-title': 'TaskManager ${baseName}' })
  kind: 'shared'
  properties: {
    displayName: 'TaskManager ${baseName}'
    category: 'workbook'
    sourceId: appInsightsResourceId
    serializedData: string(definition)
  }
}

output workbookId string = workbook.id
