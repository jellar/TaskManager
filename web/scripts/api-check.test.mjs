// S-01-07 AC2: api:check passes for a fresh client and fails for a stale one.
// Runs as part of npm "pretest" (node --test), so CI covers it.
import { strict as assert } from 'node:assert';
import { spawnSync } from 'node:child_process';
import { cpSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { test } from 'node:test';

function check(committedDir) {
  return spawnSync(process.execPath, ['scripts/api-check.mjs', '--committed', committedDir], { encoding: 'utf8' });
}

test('S-01-07 api:check passes when the client matches the OpenAPI document', () => {
  const copy = mkdtempSync(join(tmpdir(), 'api-fresh-'));
  try {
    cpSync('src/app/api', copy, { recursive: true });
    const result = check(copy);
    assert.equal(result.status, 0, result.stderr);
  } finally {
    rmSync(copy, { recursive: true, force: true });
  }
});

test('S-01-07 api:check fails and names the file when the client is stale', () => {
  const copy = mkdtempSync(join(tmpdir(), 'api-stale-'));
  try {
    cpSync('src/app/api', copy, { recursive: true });
    writeFileSync(join(copy, 'models', 'ping-response.ts'), 'export interface PingResponse { status: string }\n');
    writeFileSync(join(copy, 'models', 'orphan.ts'), 'export {};\n');
    const result = check(copy);
    assert.equal(result.status, 1);
    assert.match(result.stderr, /changed: models[\\/]ping-response\.ts/);
    assert.match(result.stderr, /stale: models[\\/]orphan\.ts/);
  } finally {
    rmSync(copy, { recursive: true, force: true });
  }
});
