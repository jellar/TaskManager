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
