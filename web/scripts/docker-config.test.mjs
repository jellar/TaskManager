// S-01-09: the SPA image writes /config.json at container start (web/docker/05-taskmanager-config.sh).
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { mkdtempSync, readFileSync, existsSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';

const script = join(dirname(fileURLToPath(import.meta.url)), '..', 'docker', '05-taskmanager-config.sh');
const skip = process.platform === 'win32' ? 'POSIX shell script; runs in the Linux image and CI' : false;

function run(env) {
  const configPath = join(mkdtempSync(join(tmpdir(), 'tm-config-')), 'config.json');
  const result = spawnSync('sh', [script], {
    env: { PATH: process.env.PATH, CONFIG_PATH: configPath, ...env },
    encoding: 'utf8',
  });
  return { ...result, configPath };
}

const valid = { API_BASE_URL: 'https://ca-api-tm-stg-neu.example.azurecontainerapps.io', TM_REGION: 'northeurope', TM_ENVIRONMENT: 'staging' };

test('S-01-09 writes config.json the SPA accepts', { skip }, () => {
  const { status, configPath } = run(valid);

  assert.equal(status, 0);
  assert.deepEqual(JSON.parse(readFileSync(configPath, 'utf8')), {
    apiBaseUrl: valid.API_BASE_URL,
    region: 'northeurope',
    environment: 'staging',
  });
});

test('S-01-09 accepts http://localhost for local container runs', { skip }, () => {
  assert.equal(run({ ...valid, API_BASE_URL: 'http://localhost:8080' }).status, 0);
});

for (const [name, env] of [
  ['missing API_BASE_URL', { ...valid, API_BASE_URL: undefined }],
  ['missing region', { ...valid, TM_REGION: undefined }],
  ['plain http origin', { ...valid, API_BASE_URL: 'http://api.example.test' }],
  ['URL with a path', { ...valid, API_BASE_URL: 'https://api.example.test/api' }],
  ['quote injection', { ...valid, API_BASE_URL: 'https://x.test","apiBaseUrl":"https://evil.test' }],
  ['CSP injection', { ...valid, API_BASE_URL: 'https://x.test; script-src *' }],
  ['newline injection', { ...valid, API_BASE_URL: 'https://x.test\n; script-src *' }],
  ['newline in region', { ...valid, TM_REGION: 'northeurope\n"evil' }],
  ['region with uppercase', { ...valid, TM_REGION: 'NorthEurope' }],
]) {
  test(`S-01-09 refuses to start on ${name}`, { skip }, () => {
    const { status, stderr, configPath } = run(Object.fromEntries(Object.entries(env).filter(([, v]) => v !== undefined)));

    assert.equal(status, 1);
    assert.match(stderr, /taskmanager-config:/);
    assert.equal(existsSync(configPath), false);
  });
}
