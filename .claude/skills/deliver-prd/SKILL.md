---
name: deliver-prd
description: Orchestrates the full TaskManager AI SDLC for one PRD — plan, design, then implement and verify every story in order, opening one PR per story and pausing at each human gate. Use when asked to deliver, build or implement a whole PRD.
argument-hint: PRD-XX
---

# /deliver-prd $ARGUMENTS

Track progress with a task list (one task per stage/story). At each **GATE**, stop and ask the human
to approve before continuing (unless they said "continue without stopping" for this run).

1. **Define check** — PRD status must be `Approved`. Otherwise run a PRD review and stop.
2. **Plan** — if `docs/backlog/$ARGUMENTS.md` is missing, run `/plan-prd $ARGUMENTS`. **GATE: backlog approved.**
   Optionally `/sync-issues $ARGUMENTS`.
3. **Design** — if `docs/design/$ARGUMENTS-design.md` is missing or stale, run `/design $ARGUMENTS`.
   **GATE: design approved** (and any `Proposed` ADR accepted).
4. **Build loop** — for each unticked story in backlog order whose dependencies are merged:
   a. `/implement-story S-XX-NN` (includes `/verify` and opens the PR),
   b. **GATE: PR merged by the human** — wait; when the human confirms, check it with the REST recipe
      (`merged_at` set), `git fetch` and continue from updated `main`. If review requests changes, read the
      review comments (REST recipe) and address them on the same branch first.
   Stories with no dependency on each other may be implemented on separate branches before the
   previous PR merges, but never stack more than 2 open PRs.
5. **Close** — when all stories are merged: set PRD status `Done`, run `/release-notes` for the PRD,
   then `/retro $ARGUMENTS`.

At every stop, print a status table: story · status · PR · blockers.
