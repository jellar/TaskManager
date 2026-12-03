// S-01-04 AC4: the dev server forwards API traffic to the address Aspire injects.
// Runs with `node --test` as the npm "pretest" step, so `npm test` (and CI) covers it.
import { strict as assert } from 'node:assert';
import { test } from 'node:test';
import { createProxyConfig, FALLBACK_API, PROXIED_PATHS } from '../proxy.conf.mjs';

test('S-01-04 proxies /api, /health and /openapi', () => {
  assert.deepEqual(Object.keys(createProxyConfig({})), PROXIED_PATHS);
});

test('S-01-04 prefers the Aspire https endpoint', () => {
  const config = createProxyConfig({
    services__api__https__0: 'https://localhost:7001',
    services__api__http__0: 'http://localhost:5001',
  });
  assert.equal(config['/api'].target, 'https://localhost:7001');
});

test('S-01-04 falls back to the Aspire http endpoint', () => {
  assert.equal(createProxyConfig({ services__api__http__0: 'http://localhost:5001' })['/health'].target, 'http://localhost:5001');
});

test('S-01-04 uses the API launch-profile port without Aspire', () => {
  assert.equal(createProxyConfig({})['/openapi'].target, FALLBACK_API);
});

test('S-01-04 rewrites the Host header and accepts the dev certificate', () => {
  const route = createProxyConfig({})['/api'];
  assert.equal(route.changeOrigin, true);
  assert.equal(route.secure, false);
});
