// S-01-10 policy tests: App Insights hardening, the 5xx alert, the workbook, and telemetry settings on the apps.
// Run: node --test "infra/tests/*.test.mjs" (needs the Bicep CLI: BICEP=<path>, `bicep` on PATH, or `az bicep`).
import { strict as assert } from 'node:assert';
import { execFileSync } from 'node:child_process';
import { readFileSync } from 'node:fs';
import { before, describe, test } from 'node:test';

function compile(file) {
  const candidates = [
    process.env.BICEP ? [process.env.BICEP, ['build', file, '--stdout']] : null,
    ['bicep', ['build', file, '--stdout']],
    ['az', ['bicep', 'build', '--file', file, '--stdout']],
  ].filter(Boolean);
  for (const [cmd, args] of candidates) {
    try {
      return JSON.parse(execFileSync(cmd, args, { encoding: 'utf8', maxBuffer: 64 * 1024 * 1024, stdio: ['ignore', 'pipe', 'pipe'] }));
    } catch (error) {
      if (error.code !== 'ENOENT') throw error;
    }
  }
  throw new Error('Bicep CLI not found: set BICEP, put bicep on PATH, or install the Azure CLI.');
}

/** Nested deployments (modules) anywhere in a compiled template, keyed by deployment name. */
function modules(node, found = new Map()) {
  for (const resource of Object.values(node.resources ?? {})) {
    if (resource.type === 'Microsoft.Resources/deployments') {
      found.set(String(resource.name).replace(/^\[format\('|'.*$/g, ''), resource);
      if (resource.properties?.template) modules(resource.properties.template, found);
    }
  }
  return found;
}

let main;
const apps = {};
const text = (value) => JSON.stringify(value);

function module(name) {
  const match = [...modules(main).entries()].find(([key]) => key === name);
  assert.ok(match, `module ${name} not found`);
  return match[1];
}

const param = (name, key) => module(name).properties.parameters[key]?.value;

function appEnv(service) {
  const app = Object.values(apps[service].resources).find((r) => r.type === 'Microsoft.App/containerApps');
  return Object.fromEntries(app.properties.template.containers[0].env.map((e) => [e.name, e.value]));
}

describe('S-01-10 observability', () => {
  before(() => {
    main = compile('infra/main.bicep');
    for (const service of ['api', 'worker', 'web']) apps[service] = compile(`infra/app/${service}.bicep`);
  });

  test('App Insights: Entra-only ingestion, client IPs masked, workspace-based, 30-day retention', () => {
    assert.equal(param('stamp-appinsights', 'disableLocalAuth'), true);
    assert.equal(param('stamp-appinsights', 'disableIpMasking'), false);
    // Workspace-based: the workspace's retention is what applies; the component's value is kept in step.
    assert.equal(param('stamp-logs', 'dataRetention'), 30);
    assert.equal(param('stamp-appinsights', 'retentionInDays'), 30);
    assert.match(text(param('stamp-appinsights', 'workspaceResourceId')), /reference\('logs'\)/);
  });

  test('only the API and Worker identities may publish telemetry', () => {
    const roles = param('stamp-appinsights', 'roleAssignments');
    assert.equal(roles.length, 2);
    assert.ok(roles.every((r) => r.roleDefinitionIdOrName === 'Monitoring Metrics Publisher' && r.principalType === 'ServicePrincipal'));
    assert.deepEqual(roles.map((r) => text(r.principalId).match(/reference\('(\w+)'\)/)[1]).sort(), ['apiIdentity', 'workerIdentity']);
  });

  test('5xx alert: > 2% of requests per service over 5 minutes, evaluated every 5 minutes (AC4)', () => {
    const alert = module('stamp-alerts-5xx').properties.parameters;
    assert.equal(alert.evaluationFrequency.value, 'PT5M');
    assert.equal(alert.windowSize.value, 'PT5M');
    const [criterion, ...more] = alert.criterias.value.allOf;
    assert.equal(more.length, 0);
    assert.equal(criterion.operator, 'GreaterThan');
    assert.equal(criterion.metricMeasureColumn, 'FailureRatePercent');
    assert.deepEqual(criterion.dimensions, [{ name: 'cloud_RoleName', operator: 'Include', values: ['*'] }]);
    assert.match(text(criterion.threshold), /thresholdPercent/);
    assert.equal(module('stamp-alerts').properties.template.parameters.thresholdPercent.defaultValue, 2);
    const query = text(module('stamp-alerts').properties.template.variables.failureRateQuery);
    assert.match(query, /Total = sum\(itemCount\), Failed = sumif\(itemCount, toint\(resultCode\) >= 500\)/);
    assert.doesNotMatch(query, /count\(\)/, 'count rows hides sampled requests; use sum(itemCount)');
    assert.match(query, /by cloud_RoleName/);
    // Aggregates only: the alert payload must not carry tenant data.
    assert.doesNotMatch(query, /tenant|customDimensions|user_/i);
    assert.match(text(alert.scopes.value), /appinsights|components/i);
    assert.deepEqual(criterion.failingPeriods, { numberOfEvaluationPeriods: 1, minFailingPeriodsToAlert: 1 });
    // Notifications reach the action group when there is one (an alert that emails nobody would pass silently otherwise).
    assert.match(text(alert.actions), /hasEmail.*actionGroupResourceIds.*stamp-alerts-actiongroup.*outputs\.resourceId/);
  });

  test('alert email comes from the azd environment and the action group exists only when it is set', () => {
    const parameters = JSON.parse(readFileSync('infra/main.parameters.json', 'utf8')).parameters;
    assert.equal(parameters.alertEmail.value, '${ALERT_EMAIL=}');
    assert.doesNotMatch(readFileSync('infra/main.parameters.json', 'utf8'), /@/, 'no committed email address');
    const alerts = module('stamp-alerts').properties.template;
    const actionGroup = Object.values(alerts.resources).find((r) => String(r.name).includes('stamp-alerts-actiongroup'));
    assert.match(text(actionGroup.condition), /hasEmail/);
    assert.match(text(actionGroup.properties.parameters.emailReceivers), /parameters\('alertEmail'\)/);
  });

  test('workbook: request rate, p50/p95 latency and failure rate per service (AC4)', () => {
    const workbook = text(module('stamp-workbook').properties.template);
    for (const fragment of [
      'bin(timestamp, 1m), cloud_RoleName',
      'percentile(duration, 50)',
      'percentile(duration, 95)',
      'sumif(itemCount, toint(resultCode) >= 500)',
      'fallbackResourceIds',
      "Microsoft.Insights/workbooks",
      'cloud_RoleName startswith \\"taskmanager-\\"',
    ]) {
      assert.ok(workbook.includes(fragment), `workbook lacks ${fragment}`);
    }
  });

  test('API and Worker export as taskmanager-<service>, connection string read from the stamp, statsbeat off (AC1)', () => {
    for (const service of ['api', 'worker']) {
      const env = appEnv(service);
      assert.equal(env.OTEL_SERVICE_NAME, `taskmanager-${service}`);
      assert.match(text(env.APPLICATIONINSIGHTS_CONNECTION_STRING), /Microsoft\.Insights\/components.*ConnectionString/);
      assert.equal(env.APPLICATIONINSIGHTS_STATSBEAT_DISABLED, 'true');
      assert.ok(env.AZURE_CLIENT_ID, `${service}: the exporter authenticates with the app identity`);
    }
    assert.equal(appEnv('web').APPLICATIONINSIGHTS_CONNECTION_STRING, undefined);
  });

  test('main outputs name the App Insights component but never expose its connection string', () => {
    assert.ok(main.outputs.APPLICATIONINSIGHTS_NAME);
    assert.doesNotMatch(text(main.outputs), /ConnectionString/i);
  });
});
