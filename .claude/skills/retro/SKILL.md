---
name: retro
description: Stage 7 (Learn) of the TaskManager AI SDLC. Reviews how delivery of a PRD (or an incident) went — PR review comments, CI failures, rework — and proposes concrete updates to CLAUDE.md, nested CLAUDE.md files, templates and skills so the agent does better next time.
argument-hint: "PRD-XX | incident description"
---

# /retro $ARGUMENTS

1. Gather evidence for the PRD's PRs using the REST recipes in `docs/sdlc/github-rest.md`: merged PRs whose title
   starts with `[PRD-XX]` or `[S-XX-` ("List merged PRs"), their inline review comments and reviews (number of
   rounds), CI check-runs on each head commit, reverted commits (`git log --grep=Revert`), and escaped bugs
   (issues labelled `bug` mentioning the story IDs).
2. Compute the metrics in `docs/sdlc/ai-sdlc.md` → "Metrics we track".
3. Find patterns: repeated reviewer corrections, recurring test gaps, slow stages, unclear PRD sections.
4. Propose at most 5 changes, each a concrete diff: a new rule line in `CLAUDE.md` / nested `CLAUDE.md`,
   a template tweak, a skill step, or a new CI check. Prefer rules that would have prevented ≥ 2 issues.
5. Write `docs/sdlc/retros/<date>-$ARGUMENTS.md` (evidence, metrics, changes) and open a PR with the edits.
