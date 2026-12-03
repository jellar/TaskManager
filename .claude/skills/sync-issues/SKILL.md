---
name: sync-issues
description: Mirrors stories from docs/backlog/PRD-XX.md into GitHub Issues (one issue per story, labelled and linked to a milestone) using the GitHub REST API via gh api. Use after a backlog PR is merged.
argument-hint: PRD-XX
---

# /sync-issues $ARGUMENTS

Use only the REST recipes in `docs/sdlc/github-rest.md` (`gh issue …` uses GraphQL, which cloud sessions
block). Start with the `REPO=…` setup line. Idempotent: never create duplicates.

1. **Labels** — list existing labels (`GET repos/$REPO/labels`); create any missing of: `prd:$ARGUMENTS`,
   `type:story`, `status:ready`, `status:in-progress`, `ai-feature` (for AI-xx stories), `size:1`, `size:2`, `size:3`.
2. **Milestone** — find a milestone titled `$ARGUMENTS <PRD title>` (`GET repos/$REPO/milestones?state=all`);
   create it if missing (description: phase and exit gate from the PRD).
3. **Issues** — list all existing issues once (`GET repos/$REPO/issues?state=all`, `--paginate`, filter out
   `pull_request`). For each story `S-XX-NN` in `docs/backlog/$ARGUMENTS.md`:
   - skip it if an issue title starts with `[S-XX-NN]`,
   - otherwise create it with `POST repos/$REPO/issues` (JSON `--input`, see recipe): title `[S-XX-NN] <story title>`;
     body = the story block (requirements, dependencies, statement, acceptance criteria, notes) followed by links to the
     PRD, backlog and design on the default branch, and the line
     "Implement with `/implement-story S-XX-NN` (or comment `@claude implement this story following /implement-story`)";
     labels `prd:$ARGUMENTS`, `type:story`, `size:N`, and `status:in-progress` if the story already has an open PR,
     else `status:ready`; the milestone number.
4. **Write back** — on a branch `docs/sync-issues-$ARGUMENTS` from `origin/main`, replace `**Issue:** #—` in each story
   block with the issue number, commit `docs(backlog): link $ARGUMENTS stories to GitHub issues [$ARGUMENTS]`, push, and
   open a PR titled `[$ARGUMENTS] Link backlog stories to GitHub issues` (`POST repos/$REPO/pulls`).
5. If a story already has an open PR, add `Closes #<issue>` to that PR's body (`PATCH repos/$REPO/pulls/<n>`).
6. **Report** — labels created, milestone (created/existing), issues created / skipped, with a story → issue table.
