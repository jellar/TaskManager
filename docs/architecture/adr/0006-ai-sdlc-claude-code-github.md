# ADR-0006: AI SDLC with Claude Code and GitHub

- Status: Accepted
- Date: 2026-12-01
- Deciders: Product owner
- Related: docs/sdlc/ai-sdlc.md

## Context
A solo developer needs agent help across planning, design, build, test, review and release, with
human control over quality and risk.

## Options considered
1. **Ad-hoc AI chat + manual coding** — low leverage, no traceability.
2. **Claude Code as implementation agent, driven by repo-resident specs, skills and subagents; GitHub as
   system of record (issues, PRs, Actions)**.

## Decision
Option 2. `CLAUDE.md` is the agent constitution; skills in `.claude/skills/` implement SDLC stages;
subagents in `.claude/agents/` provide specialist review; `claude-code-action` enables `@claude` delegation
and automatic PR review. Humans own PRD approval, design approval, merges and production deploys.

## Consequences
- Specs and conventions must be kept current — `/retro` feeds lessons back.
- Branch protection on `main`: PR required, CI required, 1 human approval.
