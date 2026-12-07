// S-01-09 policy tests: the per-service deploy modules (infra/app/*.bicep) that `azd deploy` applies, and the wiring
// between azure.yaml, the parameter files and the stamp outputs. Run: node --test "infra/tests/*.test.mjs"
// Needs the Bicep CLI: BICEP=<path to bicep>, `bicep` on PATH, or the Azure CLI (`az bicep`).
import { strict as assert } from 'node:assert';
import { execFileSync } from 'node:child_process';
import { existsSync, readFileSync } from 'node:fs';
import { before, describe, test } from 'node:test';

const services = ['api', 'worker', 'web'];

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

const templates = {};
let mainOutputs;

/** The app resource azd deploys; it must be a top-level resource so azd can find it after the deployment. */
function app(service) {
  const apps = templates[service].resources.filter((r) => r.type === 'Microsoft.App/containerApps');
  assert.equal(apps.length, 1, `${service}: expected one top-level Microsoft.App/containerApps resource`);
  return apps[0];
}

const containers = (service) => app(service).properties.template.containers;
const envOf = (container) => Object.fromEntries((container.env ?? []).map((e) => [e.name, e]));
const text = (value) => JSON.stringify(value);

describe('S-01-09 app deployment modules', () => {
  before(() => {
    for (const service of services) templates[service] = compile(`infra/app/${service}.bicep`);
    mainOutputs = compile('infra/main.bicep').outputs;
  });

  test('azure.yaml maps every service to a containerapp deploy module with a parameters file', () => {
    const yaml = readFileSync('azure.yaml', 'utf8');
    for (const service of services) {
      const block = yaml.split(/\n  (?=\w+:\n)/).find((b) => b.startsWith(`${service}:`));
      assert.ok(block, `azure.yaml has no service ${service}`);
      assert.match(block, /host: containerapp/);
      assert.match(block, new RegExp(`module: app/${service}\\b`));
      // azd uses revision-based deployment only when both files exist.
      assert.ok(existsSync(`infra/app/${service}.bicep`) && existsSync(`infra/app/${service}.parameters.json`));
    }
  });

  test('parameter files set every parameter from azd: the pushed image or a stamp output', () => {
    for (const service of services) {
      const declared = templates[service].parameters;
      const file = JSON.parse(readFileSync(`infra/app/${service}.parameters.json`, 'utf8')).parameters;
      assert.deepEqual(Object.keys(file).sort(), Object.keys(declared).sort(), `${service} parameters`);
      assert.equal(file.imageName.value, `\${SERVICE_${service.toUpperCase()}_IMAGE_NAME}`);
      for (const [name, { value }] of Object.entries(file)) {
        if (name === 'imageName') continue;
        const variable = /^\$\{([A-Z_]+)\}$/.exec(value)?.[1];
        assert.ok(variable && mainOutputs[variable], `${service}.${name} must reference a main.bicep output, got ${value}`);
      }
    }
  });

  test('apps are tagged for azd discovery and inherit the stamp tags', () => {
    for (const service of services) {
      const { variables } = templates[service];
      assert.equal(app(service).tags, "[variables('tags')]");
      assert.equal(variables.tags, `[union(resourceGroup().tags, createObject('azd-service-name', '${service}'))]`);
      assert.equal(variables.location ?? app(service).location, '[resourceGroup().location]');
    }
  });

  test('no secrets: no secret store, no registry passwords, no keys in env, identity-based image pulls', () => {
    for (const service of services) {
      const { configuration, template } = app(service).properties;
      assert.equal(configuration.secrets, undefined, `${service} defines secrets`);
      for (const registry of configuration.registries) {
        assert.equal(registry.passwordSecretRef, undefined);
        assert.match(text(registry.identity), /userAssignedIdentities/);
      }
      for (const container of [...template.containers, ...(template.initContainers ?? [])]) {
        for (const env of container.env ?? []) {
          assert.equal(env.secretRef, undefined, `${service}/${env.name}`);
          assert.doesNotMatch(env.name, /key|secret|password/i, `${service}/${env.name}`);
          assert.doesNotMatch(text(env.value), /password|AccountKey|SharedAccessKey|listKeys/i, `${service}/${env.name}`);
        }
      }
      assert.equal(app(service).identity.type, 'UserAssigned');
    }
  });

  test('API: external HTTPS ingress, at least one replica, stamp region and host filtering set', () => {
    const { configuration, template } = app('api').properties;
    assert.equal(configuration.ingress.external, true);
    assert.equal(configuration.ingress.allowInsecure, false);
    assert.ok(template.scale.minReplicas >= 1);
    const env = envOf(containers('api')[0]);
    assert.match(text(env.Stamp__Region.value), /variables\('location'\)/);
    assert.match(env.AllowedHosts.value, /^\[format\('\{0\};localhost', format\('\{0\}\.\{1\}', parameters\('apiAppName'\)/);
    assert.match(env.ConnectionStrings__taskmanager.value, /sqlConnectionPrefix.*apiIdentityName/);
    assert.match(templates.api.variables.sqlConnectionPrefix, /Authentication=Active Directory Managed Identity;User Id=/);
  });

  test('API: CORS allows exactly one origin, the stamp SPA (AC5)', () => {
    const env = envOf(containers('api')[0]);
    const origins = Object.keys(env).filter((name) => name.startsWith('Cors__AllowedOrigins__'));
    assert.deepEqual(origins, ['Cors__AllowedOrigins__0']);
    assert.match(env.Cors__AllowedOrigins__0.value, /^\[format\('https:\/\/\{0\}\.\{1\}', parameters\('webAppName'\)/);
  });

  test('API: the migrator init container runs under the migrator identity and grants data roles only (AC2)', () => {
    const [migrator, ...others] = app('api').properties.template.initContainers;
    assert.equal(others.length, 0);
    assert.deepEqual(migrator.command, ['dotnet', '/app/migrator/TaskManager.Migrator.dll']);
    assert.equal(migrator.image, containers('api')[0].image, 'migrator must ship in the same image as the API');
    const env = envOf(migrator);
    assert.match(env.AZURE_CLIENT_ID.value, /migratorIdentityName/);
    assert.match(env.ConnectionStrings__taskmanager.value, /migratorIdentityName/);
    const roles = Object.entries(env).filter(([name]) => /^Migrator__Principals__\d+__Roles__/.test(name)).map(([, e]) => e.value);
    assert.ok(roles.length > 0);
    assert.ok(roles.every((r) => ['db_datareader', 'db_datawriter'].includes(r)), `roles: ${roles}`);
    // The API process itself connects as the API identity, never as the migrator.
    assert.doesNotMatch(text(envOf(containers('api')[0])), /migratorIdentityName/);
  });

  test('each identity is exposed only to the containers that need it; the migrator to the init container only', () => {
    const expected = {
      api: { migratorIdentityName: 'Init', apiIdentityName: 'Main' },
      worker: { workerIdentityName: 'Main' },
      web: { webIdentityName: 'None' },
    };
    for (const [service, lifecycles] of Object.entries(expected)) {
      const { identity, properties } = app(service);
      const assigned = Object.keys(identity.userAssignedIdentities);
      const settings = properties.configuration.identitySettings ?? [];
      assert.equal(settings.length, assigned.length, `${service}: every assigned identity needs identitySettings`);
      const actual = Object.fromEntries(
        settings.map((s) => [Object.keys(lifecycles).find((name) => text(s.identity).includes(name)), s.lifecycle]),
      );
      assert.deepEqual(actual, lifecycles, `${service}: identity lifecycles`);
    }
  });

  test('the deploy principal may assign every role the stamp grants, and no other (README OIDC condition)', () => {
    const granted = new Set(
      [...readFileSync('infra/modules/stamp.bicep', 'utf8').matchAll(/roleDefinitionIdOrName:\s*'([^']+)'/g)].map((m) => m[1]),
    );
    const readme = readFileSync('infra/README.md', 'utf8');
    const loop = readme.match(/for role in ([\s\S]*?); do/);
    assert.ok(loop, 'README: role allow-list loop not found');
    const allowed = new Set([...loop[1].matchAll(/"([^"]+)"/g)].map((m) => m[1]));
    assert.deepEqual([...granted].sort(), [...allowed].sort());
    assert.doesNotMatch(readme, /--role "User Access Administrator"/);
  });

  test('Worker: no ingress, always one replica, connects as the worker identity', () => {
    const { configuration, template } = app('worker').properties;
    assert.equal(configuration.ingress, undefined);
    assert.equal(template.scale.minReplicas, 1);
    assert.match(envOf(containers('worker')[0]).ConnectionStrings__taskmanager.value, /workerIdentityName/);
  });

  test('HTTP probes on .NET apps send an allowed Host header (host filtering would return 400)', () => {
    for (const service of ['api', 'worker']) {
      const probes = containers(service)[0].probes;
      assert.deepEqual(probes.map((p) => p.type).sort(), ['Liveness', 'Readiness', 'Startup']);
      for (const probe of probes) {
        assert.equal(probe.httpGet.port, 8080);
        assert.equal(text(probe.httpGet.httpHeaders), "\"[variables('probeHeaders')]\"");
      }
      assert.deepEqual(templates[service].variables.probeHeaders, [{ name: 'Host', value: 'localhost' }]);
      assert.equal(probes.find((p) => p.type === 'Readiness').httpGet.path, '/health/ready');
    }
  });

  test('SPA: external ingress, API URL from the stamp, and an identity that can only pull images', () => {
    const web = app('web');
    assert.equal(web.properties.configuration.ingress.external, true);
    const env = envOf(containers('web')[0]);
    assert.match(env.API_BASE_URL.value, /https:\/\/\{0\}\.\{1\}.*apiAppName/);
    assert.ok(env.TM_REGION && env.TM_ENVIRONMENT);
    assert.deepEqual(Object.keys(web.identity.userAssignedIdentities).length, 1);
    assert.match(text(web.identity), /webIdentityName/);
  });
});
