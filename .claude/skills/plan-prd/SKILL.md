---
name: plan-prd
description: Stage 1 (Plan) of the TaskManager AI SDLC. Turns an approved PRD into a backlog of small user stories with acceptance criteria in docs/backlog/PRD-XX.md. Use when asked to plan, break down or create stories for a PRD.
argument-hint: PRD-XX
---

# /plan-prd $ARGUMENTS

1. Resolve the PRD file `docs/prd/$ARGUMENTS-*.md`. Stop if its status is not `Approved` — tell the
   human and offer a PRD review instead (gaps, contradictions, untestable requirements).
2. Read `docs/prd/README.md` to see dependencies on other PRDs and whether their backlogs exist.
3. Delegate to the **product-analyst** subagent: "Plan $ARGUMENTS into `docs/backlog/$ARGUMENTS.md`".
4. Check its output yourself:
   - every requirement ID in the PRD is covered (coverage table at the bottom of the backlog),
   - no story > 3 points; each has a negative and an isolation criterion where relevant,
   - stories are ordered and dependencies point only backwards.
5. Create branch `docs/plan-$ARGUMENTS`, commit `docs(backlog): plan $ARGUMENTS`, push, and open a PR titled
   `[$ARGUMENTS] Backlog` with the REST recipe in `docs/sdlc/github-rest.md` (skip the PR if there is no `origin`). Set PRD status to `In delivery` only after merge.
6. Reply with: story count, total points, open questions needing a human answer.
