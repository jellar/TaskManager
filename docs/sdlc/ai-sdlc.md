# AI SDLC Framework — TaskManager

This framework turns an approved PRD into shipped, tested code using Claude Code as the
implementation agent and GitHub as the system of record. The human is product owner, architect
and final reviewer; Claude plans, designs, implements, tests and documents.

## Principles

1. **Specs before code.** Every line of code traces to a story, every story to a PRD requirement.
2. **Repo is the context.** PRDs, designs, ADRs and conventions live in the repo so every agent run
   (local, cloud or GitHub Action) starts with the same knowledge.
3. **Humans own the gates.** Agents propose; humans approve PRDs, designs, merges and deploys.
4. **Small batches.** One story = one branch = one PR, reviewable in under 15 minutes.
5. **Automated evidence.** CI, tests, evals and AI review produce the evidence a human needs to approve.
6. **Close the loop.** Lessons from review and production flow back into `CLAUDE.md` and conventions.

## Roles

| Role | Who | Responsibilities |
| --- | --- | --- |
| Product owner / architect | Human | Writes or approves PRDs, approves designs and ADRs, merges PRs, approves production deploys |
| Implementation agent | Claude Code (local, cloud session, or `@claude` in GitHub) | Runs the skills below; writes code, tests, docs |
| `product-analyst` subagent | Claude subagent | PRD → stories with acceptance criteria; gap analysis |
| `architect` subagent | Claude subagent | Design notes, ADRs, API contracts, data model changes, threat model |
| `test-engineer` subagent | Claude subagent | Unit, integration, isolation and e2e tests from acceptance criteria |
| `security-reviewer` subagent | Claude subagent | OWASP, tenant isolation, secrets, residency, prompt-injection review |
| `ai-evaluator` subagent | Claude subagent | Golden datasets, eval runs, prompt regression analysis for AI-xx features |
| `code-reviewer` subagent | Claude subagent + GitHub Action | Correctness and convention review of diffs |

## Lifecycle stages

| # | Stage | Trigger | Output (artifact) | Gate |
| --- | --- | --- | --- | --- |
| 0 | **Define** | Human writes/edits PRD from `docs/templates/prd-template.md` | `docs/prd/PRD-XX-*.md` with status `Approved` | Human sets status `Approved` |
| 1 | **Plan** | `/plan-prd PRD-XX` | `docs/backlog/PRD-XX.md` (stories S-XX-NN, estimates, order, dependencies); optional GitHub Issues via `/sync-issues PRD-XX` | Human reviews backlog PR |
| 2 | **Design** | `/design PRD-XX` (or a single story) | `docs/design/PRD-XX-design.md`, OpenAPI changes, EF model changes, ADRs if a rule changes | Human approves design PR |
| 3 | **Build** | `/implement-story S-XX-NN` | Branch `feat/S-XX-NN-*`, code + tests + docs, PR opened | CI green |
| 4 | **Verify** | `/verify` (also run inside `/implement-story`) | Test gaps filled, security + isolation review, AI evals for AI stories, report in PR | No open blocking findings |
| 5 | **Review** | PR opened | Claude review (GitHub Action), human review | Human approves + merges |
| 6 | **Release** | `/release-notes` then `deploy.yml` | `docs/releases/vX.Y.Z.md`, deployed stamp | Human approves `production` environment |
| 7 | **Learn** | `/retro` after each PRD (or incident) | Updates to `CLAUDE.md`, nested CLAUDE.md, templates, skills | Human merges retro PR |

`/deliver-prd PRD-XX` runs stages 1–5 for every story in a PRD, stopping at each human gate.

## Status flow

```
PRD:    Draft ─▶ In review ─▶ Approved ─▶ In delivery ─▶ Done
Story:  Planned ─▶ Ready (DoR met) ─▶ In progress ─▶ In review ─▶ Done (merged)
```

Status lives in the PRD header, the checkbox list in `docs/backlog/PRD-XX.md`, and GitHub issue
labels (`status:ready`, `status:in-progress`, …). The agent updates them in the same PR as the work.

## How to run it

**Local or cloud Claude Code session (main path)**

```bash
claude                       # in the repo root
> /plan-prd PRD-03
> /design PRD-03
> /implement-story S-03-01
> /deliver-prd PRD-03        # or run the full loop with checkpoints
```

**From GitHub (asynchronous)**

- Comment `@claude implement S-03-02 following /implement-story` on the story issue — the
  `claude.yml` workflow runs Claude Code, which pushes a `claude/…` branch and opens a PR.
- `claude-review.yml` reviews each PR when it is opened, marked ready or reopened (not on every push; docs-only and
  Dependabot PRs are skipped). For a fresh review after new pushes, comment `@claude review this PR`.
- Authentication: repository secret `CLAUDE_CODE_OAUTH_TOKEN` from `claude setup-token` (Claude Pro/Max subscription;
  usage counts against the subscription, no API billing). Optional repository variable `CLAUDE_MODEL` picks the model.
  Do not also set `ANTHROPIC_API_KEY`: it would take precedence and bill the API.

## Quality gates in CI

| Gate | Tool | Blocking |
| --- | --- | --- |
| Build, format, analyzers (warnings as errors) | `dotnet build`, `dotnet format --verify-no-changes` | Yes |
| Unit + integration tests (Testcontainers SQL) | xUnit | Yes |
| Tenant isolation suite | xUnit `[Trait("Category","Isolation")]` | Yes |
| Architecture tests (layer rules, no direct OpenAI use) | NetArchTest | Yes |
| Frontend lint, unit tests, build | ESLint, Jest/Vitest, `ng build` | Yes |
| E2E smoke | Playwright | Yes on `main`, optional on PR |
| AI evals (when `prompts/` or AI code changes) | `evals.yml` | Yes, thresholds per PRD |
| Security | CodeQL, Dependabot, secret scanning | Yes for high/critical |
| AI code review | Claude Code Action | Advisory |

## Metrics we track (to tune delegation)

- Lead time: story `Ready` → merged.
- PR size and review rounds per PR.
- Share of agent-written lines surviving review unchanged.
- Escaped defects per PRD; CI failure rate on agent PRs.
- AI feature quality: acceptance rates from PRD-08 telemetry.

Review these in `/retro`; tighten rules where agents struggle, delegate more where they excel.
