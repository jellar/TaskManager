---
name: retro
description: Stage 7 (Learn) of the TaskManager AI SDLC. Reviews how delivery of a PRD (or an incident) went — PR review comments, CI failures, rework — and proposes concrete updates to CLAUDE.md, nested CLAUDE.md files, templates and skills so the agent does better next time.
argument-hint: "PRD-XX | incident description"
---

# /retro $ARGUMENTS

1. Gather evidence for the PRD's PRs (`gh pr list --search "PRD-XX OR S-XX- in:title" --state merged`):
   review comments (`gh api repos/{owner}/{repo}/pulls/<n>/comments`), number of review rounds, CI failures,
   reverted commits, escaped bugs (issues labelled `bug` referencing the stories).
2. Compute the metrics in `docs/sdlc/ai-sdlc.md` → "Metrics we track".
3. Find patterns: repeated reviewer corrections, recurring test gaps, slow stages, unclear PRD sections.
4. Propose at most 5 changes, each a concrete diff: a new rule line in `CLAUDE.md` / nested `CLAUDE.md`,
   a template tweak, a skill step, or a new CI check. Prefer rules that would have prevented ≥ 2 issues.
5. Write `docs/sdlc/retros/<date>-$ARGUMENTS.md` (evidence, metrics, changes) and open a PR with the edits.
