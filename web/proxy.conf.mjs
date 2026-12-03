// Dev-server proxy: the browser calls the SPA origin and the dev server forwards API traffic,
// so local development needs no CORS. Aspire injects the API address (S-01-04).
export const PROXIED_PATHS = ['/api', '/health', '/openapi'];
export const FALLBACK_API = 'http://localhost:5266';

/** Builds the proxy table from environment variables (Aspire service discovery). */
export function createProxyConfig(env = process.env) {
  const target = env['services__api__https__0'] || env['services__api__http__0'] || FALLBACK_API;
  const route = { target, secure: false, changeOrigin: true };
  return Object.fromEntries(PROXIED_PATHS.map((path) => [path, route]));
}

export default createProxyConfig();
