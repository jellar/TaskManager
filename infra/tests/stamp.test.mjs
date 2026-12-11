// S-01-08 policy tests: compile infra/main.bicep and check the guarantees the stamp must keep
// (residency, no keys, RBAC, tags, diagnostics). Run: node --test infra/tests
// Needs the Bicep CLI: BICEP=<path to bicep>, `bicep` on PATH, or the Azure CLI (`az bicep`).
import { strict as assert } from 'node:assert';
import { execFileSync } from 'node:child_process';
import { before, describe, test } from 'node:test';

let template;

function compile() {
  const candidates = [
    process.env.BICEP ? [process.env.BICEP, ['build', 'infra/main.bicep', '--stdout']] : null,
    ['bicep', ['build', 'infra/main.bicep', '--stdout']],
    ['az', ['bicep', 'build', '--file', 'infra/main.bicep', '--stdout']],
  ].filter(Boolean);
  for (const [cmd, args] of candidates) {
    try {
      // The compiled template inlines every AVM module (several MB).
      return JSON.parse(execFileSync(cmd, args, { encoding: 'utf8', maxBuffer: 64 * 1024 * 1024, stdio: ['ignore', 'pipe', 'pipe'] }));
    } catch (error) {
      if (error.code !== 'ENOENT') throw error;
    }
  }
  throw new Error('Bicep CLI not found: set BICEP, put bicep on PATH, or install the Azure CLI.');
}

/** All nested deployments (modules) anywhere in the compiled template, keyed by deployment name. */
function modules(node = template, found = new Map()) {
  for (const resource of Object.values(node.resources ?? {})) {
    if (resource.type === 'Microsoft.Resources/deployments') {
      found.set(String(resource.name).replace(/^\[format\('|'.*$/g, ''), resource);
      if (resource.properties?.template) modules(resource.properties.template, found);
    }
  }
  return found;
}

function moduleParams(name) {
  const match = [...modules().entries()].find(([key]) => key.startsWith(name));
  assert.ok(match, `module deployment "${name}" not found; have: ${[...modules().keys()].join(', ')}`);
  return match[1].properties.parameters;
}

const value = (params, key) => params[key]?.value;

describe('S-01-08 stamp infrastructure', () => {
  before(() => {
    template = compile();
  });

  test('location is limited to EU/UK regions (NFR-01)', () => {
    assert.deepEqual([...template.parameters.location.allowedValues].sort(), ['northeurope', 'uksouth', 'ukwest', 'westeurope']);
  });

  test('main.parameters.json (azd) supplies every required parameter and nothing unknown', async () => {
    const { readFile } = await import('node:fs/promises');
    const file = JSON.parse(await readFile('infra/main.parameters.json', 'utf8')).parameters;
    const declared = template.parameters;
    for (const name of Object.keys(file)) assert.ok(declared[name], `unknown parameter ${name}`);
    for (const [name, spec] of Object.entries(declared)) {
      if (spec.defaultValue === undefined) assert.ok(file[name], `required parameter ${name} missing`);
    }
    assert.equal(file.location.value, '${AZURE_LOCATION}');
    assert.equal(file.environmentName.value, '${AZURE_ENV_NAME}');
  });

  test('outputs expose no keys, secrets or connection strings', () => {
    for (const [name, output] of Object.entries(template.outputs)) {
      const text = JSON.stringify(output);
      // "KEY_VAULT" names a vault, not a key; any other "key" in a name is suspicious.
      assert.doesNotMatch(name.replace(/KEY_VAULT/g, ''), /key|secret|password|connection/i, `output ${name}`);
      assert.doesNotMatch(text, /listKeys|listConnectionStrings|connectionString|primaryKey/i, `output ${name}`);
      assert.notEqual(output.type, 'secureString');
    }
  });

  test('Azure SQL accepts Entra authentication only, with the migrator identity as admin', () => {
    const admins = value(moduleParams('stamp-sql'), 'administrators');
    assert.equal(admins.azureADOnlyAuthentication, true);
    assert.equal(admins.principalType, 'Application');
    assert.match(JSON.stringify(admins), /migrator/);
    // S-01-09: Azure SQL matches service principals by client (application) ID; an object ID never logs in.
    assert.equal(admins.sid, "[reference('migratorIdentity').outputs.clientId.value]");
  });

  test('storage disables shared keys and public blob access', () => {
    const p = moduleParams('stamp-storage');
    assert.equal(value(p, 'allowSharedKeyAccess'), false);
    assert.equal(value(p, 'allowBlobPublicAccess'), false);
    assert.equal(value(p, 'minimumTlsVersion'), 'TLS1_2');
  });

  test('zone-redundant storage is used only in allowed regions that have availability zones', () => {
    const stamp = [...Object.values(template.resources)].find((r) => r.name === 'stamp').properties.template;
    // UK West has no availability zones; ZRS deployments fail there (S-01-08 review).
    assert.deepEqual([...stamp.variables.zoneRegions].sort(), ['northeurope', 'uksouth', 'westeurope']);
    const allowed = template.parameters.location.allowedValues;
    assert.ok(stamp.variables.zoneRegions.every((r) => allowed.includes(r)));
    assert.match(JSON.stringify(moduleParams('stamp-storage').skuName), /hasZones.*Standard_ZRS.*Standard_LRS/);
  });

  test('Service Bus disables local (SAS) auth and defines the domain-events topic', () => {
    const p = moduleParams('stamp-servicebus');
    assert.equal(value(p, 'disableLocalAuth'), true);
    assert.ok(value(p, 'topics').some((t) => t.name === 'domain-events'));
  });

  test('every Service Bus topic has a subscription; the Worker subscribes to domain-events (ADR-0004)', () => {
    // A topic without subscriptions drops what is published to it; the local emulator refuses to start.
    const topics = value(moduleParams('stamp-servicebus'), 'topics');
    for (const topic of topics) assert.ok(topic.subscriptions?.length, `topic ${topic.name} has no subscription`);
    const domainEvents = topics.find((t) => t.name === 'domain-events');
    assert.ok(domainEvents.subscriptions.some((s) => s.name === 'worker'), 'domain-events needs the worker subscription');
  });

  test('Key Vault uses RBAC with purge protection', () => {
    const p = moduleParams('stamp-keyvault');
    assert.equal(value(p, 'enableRbacAuthorization'), true);
    assert.equal(value(p, 'enablePurgeProtection'), true);
  });

  test('container registry has the admin user disabled', () => {
    assert.equal(value(moduleParams('stamp-registry'), 'acrAdminUserEnabled'), false);
  });

  test('Log Analytics keeps 30 days of data', () => {
    assert.equal(value(moduleParams('stamp-logs'), 'dataRetention'), 30);
  });

  test('identities get least-privilege roles (no keys anywhere)', () => {
    const roles = (name) => JSON.stringify(value(moduleParams(name), 'roleAssignments') ?? []);
    assert.match(roles('stamp-registry'), /AcrPull/);
    // S-01-09: the SPA identity only pulls images.
    for (const name of ['stamp-keyvault', 'stamp-storage', 'stamp-servicebus']) assert.doesNotMatch(roles(name), /webIdentity/);
    assert.match(roles('stamp-registry'), /reference\('webIdentity'\)/);
    assert.match(roles('stamp-keyvault'), /Key Vault Secrets User/);
    assert.match(roles('stamp-storage'), /Storage Blob Data Contributor/);
    assert.match(roles('stamp-servicebus'), /Azure Service Bus Data Sender/);
    assert.match(roles('stamp-servicebus'), /Azure Service Bus Data Receiver/);
  });

  test('every AVM resource module gets the stamp tags', () => {
    const resourceModules = [...modules().entries()].filter(([name]) => name.startsWith('stamp-'));
    assert.ok(resourceModules.length >= 9, `expected the stamp modules, got ${resourceModules.length}`);
    for (const [name, module] of resourceModules) {
      assert.ok(module.properties.parameters.tags, `${name} has no tags parameter`);
    }
  });

  test('data and messaging resources send diagnostics to the stamp workspace', () => {
    const targets = [
      ...['stamp-keyvault', 'stamp-registry', 'stamp-storage', 'stamp-servicebus'].map((name) => [
        name,
        value(moduleParams(name), 'diagnosticSettings'),
      ]),
      // Azure SQL emits diagnostics per database, not per server.
      ...value(moduleParams('stamp-sql'), 'databases').map((db) => [`stamp-sql/${db.name}`, db.diagnosticSettings]),
    ];
    for (const [name, settings] of targets) {
      assert.ok(Array.isArray(settings) && settings.length > 0, `${name} has no diagnosticSettings`);
      // Compiled form of `logs.outputs.resourceId` (the stamp's Log Analytics module).
      assert.match(JSON.stringify(settings), /reference\('logs'\)\.outputs\.resourceId/, `${name} diagnostics must target the stamp workspace`);
    }
  });
});
