# Frontend conventions (web/)

- Angular 22 (ADR-0007), zoneless: standalone components only, `ChangeDetectionStrategy.OnPush`, **signals** for state
  (`signal`, `computed`, `resource`/`httpResource`), new control flow (`@if`, `@for` with `track`).
- Structure: `src/app/features/<area>/` (routes, pages, components), `src/app/core/` (auth, http
  interceptors, tenant/region), `src/app/shared/` (UI primitives), `src/app/api/` (**generated** client — never hand-edit).
- Auth via MSAL Angular; tokens attached by interceptor; 401 → re-login, 403 → access-denied page.
- Forms: typed reactive forms; show server problem+json validation errors inline.
- Drag-and-drop (board, backlog): Angular CDK; keyboard alternatives required (WCAG 2.2 AA).
- Real-time: one `RealtimeService` wrapping `@microsoft/signalr`, exposing signals per board/issue.
- AI UI: always render AI output as a reviewable suggestion with an "AI-generated" badge, accept/edit/reject
  controls and thumbs up/down feedback. Never auto-save AI output.
- Tests: Vitest (Angular CLI unit-test builder) + Angular Testing Library; `data-testid` attributes for Playwright.
- No new UI library without an ADR; use Angular Material + CDK.
- No third-party CDNs or font/icon services (EU/UK residency, GDPR): fonts via `@fontsource/*` in `angular.json`
  styles; icons as inline SVG with `aria-hidden="true"` inside a labelled button. Keep CSP-friendly: no inline
  scripts or `on*` attributes (critical-CSS inlining is off in production).
- Runtime config comes from `/config.json` via `APP_CONFIG` (`core/config/app-config.ts`); never hardcode API URLs.
- API calls use the **generated client** only (`src/app/api`, ng-openapi-gen, never hand-edited, not linted):
  `inject(Api).invoke(fn, params)` with functions from `api/fn/<tag>/…`, usually inside `resource()` / `rxResource()`.
  After an API change run `npm run api:generate` and commit the result; `npm run api:check` fails when it is stale.
- `correlationIdInterceptor` tags API calls with `X-Correlation-ID`; status-style calls use `withTimeout` so a stalled
  request ends in an error state the user can retry.
