---
name: release-notes
description: Stage 6 (Release) of the TaskManager AI SDLC. Drafts release notes from merged PRs since the last tag, grouped by PRD and story, including migrations, config changes, AI prompt versions and rollback notes. Use before a deployment or when a PRD is completed.
argument-hint: "[vX.Y.Z | PRD-XX]"
---

# /release-notes $ARGUMENTS

1. Find the last tag (`git describe --tags --abbrev=0`, or the first commit if none) and its date.
2. Collect merged PRs since then with the "List merged PRs" REST recipe in `docs/sdlc/github-rest.md`
   (filter `merged_at` > tag date), falling back to `git log <tag>..origin/main` when there is no `origin`.
3. Group by PRD → story ID. For each: one line of user-facing change.
4. Add sections: **Database migrations** (names, reversible?), **Config / Key Vault settings** added,
   **AI prompt versions** changed with eval results, **Breaking API changes**, **Rollback plan**.
5. Write `docs/releases/<version>.md` (propose the next SemVer version if none given) on a `docs/release-<version>`
   branch and open a PR with the REST recipe. Creating the GitHub release/tag is a human step after merge
   (recipe in `docs/sdlc/github-rest.md` → Releases).
