# ADR-0007: Angular 22 as the frontend baseline (replaces Angular 20)

- Status: Accepted (by product owner, 2026-12-01)
- Date: 2026-12-01
- Deciders: Product owner
- Related: PRD-01 (S-01-03), CLAUDE.md "Tech stack", web/CLAUDE.md

## Context
The product requirements and `CLAUDE.md` name Angular 20. Angular 20's long-term support ended on
2026-11-28 ([angular.dev releases](https://angular.dev/reference/releases), [endoflife.date](https://endoflife.date/angular)),
so starting a greenfield app on it means no security fixes from day one. Angular 22 (June 2026) is the current major;
from v22 Angular moves to a 12-month major cycle with about 24 months of active + LTS support, and the next major
(v23) is expected around June 2027.

## Options considered
1. **Stay on Angular 20** — matches the PRD text; unsupported, immediate upgrade debt. Rejected.
2. **Angular 21** — supported, but leaves LTS sooner than 22 and still needs an upgrade before launch planning ends.
3. **Angular 22** — current major, longest support window, Vitest as the default unit test runner (since v21),
   zoneless change detection and signal-first APIs that match `web/CLAUDE.md`.

## Decision
Option 3: Angular 22 (latest 22.x), Angular Material 22, Vitest via the Angular CLI unit-test builder.

## Consequences
- Update `CLAUDE.md` "Tech stack", `web/CLAUDE.md` and PRD-00/PRD-01 text from "Angular 20" to "Angular 22" in the
  PR that accepts this ADR.
- New apps are zoneless by default; any library needing zone.js must be justified.
- Plan one major upgrade (to v23) after the beta, not before.
