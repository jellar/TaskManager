---
name: sync-issues
description: Mirrors stories from docs/backlog/PRD-XX.md into GitHub Issues (one issue per story, labelled and linked to a milestone) using the gh CLI. Use after a backlog PR is merged.
argument-hint: PRD-XX
---

# /sync-issues $ARGUMENTS

Requires `gh auth status` to succeed. Idempotent: never create duplicates.

1. Ensure labels exist (create if missing): `prd:$ARGUMENTS`, `type:story`, `status:ready`,
   `status:in-progress`, `ai-feature` (for AI-xx stories), `size:1`, `size:2`, `size:3`.
2. Ensure a milestone named after the PRD title exists.
3. For each story `S-XX-NN` in `docs/backlog/$ARGUMENTS.md`:
   - search: `gh issue list --search "S-XX-NN in:title" --state all`; skip if found,
   - otherwise `gh issue create` with title `[S-XX-NN] <story title>`, body = the story block
     (statement, acceptance criteria, dependencies, PRD link), labels, milestone.
4. Write the issue numbers back into the backlog file next to each story (`Issue: #123`) and commit.
5. Report created / skipped counts.
