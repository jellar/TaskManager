// 5xx alert for the stamp (S-01-10 AC4): fires when more than 2% of a service's requests fail with 5xx in 5 minutes.
// The query aggregates per service (cloud_RoleName) only, so the alert payload carries no tenant data.
param location string
param baseName string
param tags object

@description('Resource ID of the stamp Application Insights component.')
param appInsightsResourceId string

@description('Operator email for alert notifications. Empty: no action group; the alert still shows in the portal.')
param alertEmail string

@description('Failure-rate threshold in percent (approved design: 2).')
param thresholdPercent int = 2

var hasEmail = !empty(alertEmail)

// Requests with a server error, as a percentage of all requests, per service in the evaluation window.
// sum(itemCount) counts requests, not rows, so the rate stays right if sampling is ever turned on.
var failureRateQuery = '''
requests
| summarize Total = sum(itemCount), Failed = sumif(itemCount, toint(resultCode) >= 500) by cloud_RoleName
| where Total > 0
| extend FailureRatePercent = 100.0 * Failed / Total
'''

// Action groups are global resources. The notification holds the rule name, service name and rate, no tenant data.
module actionGroup 'br/public:avm/res/insights/action-group:0.8.0' = if (hasEmail) {
  name: 'stamp-alerts-actiongroup'
  params: {
    name: 'ag-${baseName}'
    groupShortName: take(replace('tm${baseName}', '-', ''), 12)
    location: 'global'
    tags: tags
    emailReceivers: [{ name: 'operator', emailAddress: alertEmail, useCommonAlertSchema: true }]
  }
}

module failureRateAlert 'br/public:avm/res/insights/scheduled-query-rule:0.6.1' = {
  name: 'stamp-alerts-5xx'
  params: {
    name: 'alert-5xx-${baseName}'
    location: location
    tags: tags
    alertDisplayName: 'TaskManager ${baseName}: 5xx > ${thresholdPercent}% of requests (5 min)'
    alertDescription: 'More than ${thresholdPercent}% of a service\'s requests returned 5xx in the last 5 minutes. See the TaskManager workbook.'
    severity: 2
    scopes: [appInsightsResourceId]
    evaluationFrequency: 'PT5M'
    windowSize: 'PT5M'
    autoMitigate: true
    criterias: {
      allOf: [
        {
          query: failureRateQuery
          timeAggregation: 'Maximum'
          metricMeasureColumn: 'FailureRatePercent'
          dimensions: [{ name: 'cloud_RoleName', operator: 'Include', values: ['*'] }]
          operator: 'GreaterThan'
          threshold: thresholdPercent
          failingPeriods: { numberOfEvaluationPeriods: 1, minFailingPeriodsToAlert: 1 }
        }
      ]
    }
    actions: hasEmail ? { actionGroupResourceIds: [actionGroup!.outputs.resourceId] } : null
  }
}
