// Fails when the committed API client (src/app/api) is out of date with the OpenAPI document
// (src/TaskManager.Api/openapi/v1.json, regenerated on every API build). S-01-07.
import { execFileSync } from 'node:child_process';
import { mkdtempSync, readdirSync, readFileSync, rmSync, statSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, relative } from 'node:path';

const flag = process.argv.indexOf('--committed');
const committed = flag > -1 ? process.argv[flag + 1] : 'src/app/api';
const fresh = mkdtempSync(join(tmpdir(), 'api-check-'));

function files(dir) {
  return readdirSync(dir).flatMap((name) => {
    const path = join(dir, name);
    return statSync(path).isDirectory() ? files(path) : [path];
  });
}

try {
  execFileSync('npx', ['ng-openapi-gen', '--config', 'ng-openapi-gen.json', '--output', fresh], {
    stdio: ['ignore', 'ignore', 'inherit'], // keep generator errors visible
    shell: process.platform === 'win32',
  });
  const expected = new Map(files(fresh).map((f) => [relative(fresh, f), readFileSync(f, 'utf8')]));
  const actual = new Map(files(committed).map((f) => [relative(committed, f), readFileSync(f, 'utf8')]));
  const problems = [
    ...[...expected.keys()].filter((f) => !actual.has(f)).map((f) => `missing: ${f}`),
    ...[...actual.keys()].filter((f) => !expected.has(f)).map((f) => `stale: ${f}`),
    ...[...expected.keys()].filter((f) => actual.has(f) && actual.get(f) !== expected.get(f)).map((f) => `changed: ${f}`),
  ];
  if (problems.length > 0) {
    console.error(`API client is out of date. Run "npm run api:generate" and commit:\n  ${problems.join('\n  ')}`);
    process.exit(1);
  }
  console.log(`API client is up to date (${expected.size} files).`);
} finally {
  rmSync(fresh, { recursive: true, force: true });
}
