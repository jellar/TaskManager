---
name: design
description: Stage 2 (Design) of the TaskManager AI SDLC. Produces or updates docs/design/PRD-XX-design.md (API contract, data model, events, UI, AI prompts, threat model) for a PRD or a single story, plus ADR drafts when an architecture rule changes.
argument-hint: PRD-XX | S-XX-NN
---

# /design $ARGUMENTS

1. Identify scope: a whole PRD (`PRD-XX`) or one story (`S-XX-NN` → its PRD).
2. Read the backlog `docs/backlog/PRD-XX.md`; stop if it does not exist (run `/plan-prd` first).
3. Delegate to the **architect** subagent to write/update `docs/design/PRD-XX-design.md` from
   `docs/templates/design-template.md`, including per-story implementation notes.
4. If the design changes the API, draft the OpenAPI delta in the design note (the code PR regenerates the spec).
5. If any `CLAUDE.md` architecture rule would change, the architect drafts an ADR via `/new-adr` with status
   `Proposed`. Highlight it to the human — it blocks implementation until accepted.
6. Commit on branch `docs/design-PRD-XX`, push, open a PR `[PRD-XX] Design` with the REST recipe in
   `docs/sdlc/github-rest.md`, and summarise key decisions and risks in 5–10 bullets for the human reviewer.
