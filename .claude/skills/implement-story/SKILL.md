---
name: implement-story
description: Stage 3 (Build) of the TaskManager AI SDLC. Implements one story S-XX-NN end to end — branch, failing acceptance tests, vertical-slice code (API + domain + data + UI), docs, verification and a pull request. Use when asked to implement, build or code a story.
argument-hint: S-XX-NN
---

# /implement-story $ARGUMENTS

## 0. Ready check
- Find the story in `docs/backlog/PRD-XX.md`. Check the Definition of Ready
  (`docs/sdlc/definition-of-done.md`). If not ready, stop and say what is missing.
- Read: `CLAUDE.md`, the PRD, the design note section for this story, nested `CLAUDE.md` for every area
  you will touch, and the code you will change.
- Dependencies merged? `git fetch origin && git log origin/main --oneline | grep S-XX-NN` for each.

## 1. Branch
`git switch -c feat/$ARGUMENTS-<short-slug> origin/main`

## 2. Plan (write it down before coding)
Post a short plan in the conversation: files to add/change, migrations, endpoints, components, tests.
Keep it inside the story scope.

## 3. Tests first
Write failing tests for each acceptance criterion (see `tests/CLAUDE.md`), tagged `[Trait("Story","$ARGUMENTS")]`,
including authz and cross-tenant cases. Run them and confirm they fail for the right reason.

## 4. Implement
Vertical slice: domain → infrastructure (EF config, migration named with the story ID without hyphens, e.g. `S03_07_<Name>`, via `dotnet dotnet-ef` — see `src/CLAUDE.md`) → API feature
folder → Angular feature. Follow nested CLAUDE.md rules. Commit in logical steps:
`feat(<area>): <what> [$ARGUMENTS]`.

## 5. Make it green
`dotnet build`, `dotnet format --verify-no-changes`, `dotnet test`; in `web/`: `npm run lint`, `npm test`,
`npm run build`. Fix until green. Regenerate OpenAPI + Angular client if the API changed.

## 6. Verify
Run `/verify` (test gaps, security/isolation review, AI evals if applicable). Fix all Blocker/High findings.

## 7. Docs
Tick the story in `docs/backlog/PRD-XX.md`; update the design note if you diverged; update
`docs/architecture/data-inventory.md` for new personal data.

## 8. Pull request
Push with `git push -u origin HEAD`. Write the PR body to a temp file from `.github/pull_request_template.md`
(summary, acceptance criteria checklist with test names, verification report, assumptions, `Closes #<issue>` —
the issue number is in the backlog story block), then open the PR with the REST recipe in
`docs/sdlc/github-rest.md` (`gh api "repos/$REPO/pulls" … -F body=@<file>`; `gh pr create` does not work in cloud
sessions). Title: `[$ARGUMENTS] <story title>`. Move the issue label `status:ready` → `status:in-progress`.
Never merge it yourself.

Reply with the PR link, what was built, and any assumptions the human must confirm.
