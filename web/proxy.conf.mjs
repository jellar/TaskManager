// Dev-server proxy: the browser calls the SPA origin and the dev server forwards API traffic,
// so local development needs no CORS. Aspire injects the API address (S-01-04).
const target =
  process.env['services__api__https__0'] ||
  process.env['services__api__http__0'] ||
  'http://localhost:5266';

const route = { target, secure: false, changeOrigin: true };

export default {
  '/api': route,
  '/health': route,
  '/openapi': route,
};
