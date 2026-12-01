# Product requirements (PRDs)

Each PRD covers one feature area and is the input to the AI SDLC (`docs/sdlc/ai-sdlc.md`).
The human approves a PRD by setting its status to **Approved**; then run `/deliver-prd PRD-XX` (or stage by stage:
`/plan-prd` → `/design` → `/implement-story`).

| PRD | Area | Phase | Depends on | Status | Backlog | Design |
| --- | --- | --- | --- | --- | --- | --- |
| [PRD-00](PRD-00-product-overview.md) | Product overview (vision, personas, NFRs, metrics) | — | — | Approved | — | — |
| [PRD-01](PRD-01-platform-foundation.md) | Platform foundation and DevEx | Wk 1–2 | 00 | In delivery | [Backlog](../backlog/PRD-01.md) | [Design](../design/PRD-01-design.md) (draft) |
| [PRD-02](PRD-02-tenancy-identity-access.md) | Tenancy, identity and access | Wk 1–2 | 01 | In review | — | — |
| [PRD-03](PRD-03-projects-issues.md) | Projects and issues | Wk 3–4 | 02 | In review | — | — |
| [PRD-04](PRD-04-backlog-filters.md) | Backlog and structured search | Wk 3–4 | 03 | In review | — | — |
| [PRD-05](PRD-05-sprints-board-reports.md) | Sprints, board, reports, real-time | Wk 5–6 | 03, 04 | In review | — | — |
| [PRD-06](PRD-06-workflows-custom-fields.md) | Workflows and custom fields | Wk 5–6 | 03 | In review | — | — |
| [PRD-07](PRD-07-audit-notifications-api.md) | Audit, notifications, public API | Wk 5–6, 11–12 | 02, 03 | In review | — | — |
| [PRD-08](PRD-08-ai-platform-gateway.md) | AI platform: gateway, guardrails, evals | Wk 7–8 | 01, 02, 07 | In review | — | — |
| [PRD-09](PRD-09-ai-story-generation.md) | AI-01 Story generation | Wk 7–8 | 03, 08 | In review | — | — |
| [PRD-10](PRD-10-ai-smart-triage.md) | AI-02 Smart triage | Wk 7–8 | 03, 06, 08, 11 (index) | In review | — | — |
| [PRD-11](PRD-11-ai-nl-search.md) | AI-03 Natural-language search | Wk 9–10 | 03, 04, 05, 08 | In review | — | — |
| [PRD-12](PRD-12-gdpr-data-rights.md) | GDPR, data rights, residency | Wk 9–10 | 02, 03, 07, 11 | In review | — | — |
| [PRD-13](PRD-13-beta-launch.md) | Beta launch readiness | Wk 11–12 | all | In review | — | — |

## Delivery order

```mermaid
flowchart LR
  P01[PRD-01 Foundation] --> P02[PRD-02 Tenancy]
  P02 --> P03[PRD-03 Issues] --> P04[PRD-04 Backlog]
  P03 --> P06[PRD-06 Workflows]
  P04 --> P05[PRD-05 Sprints/Board]
  P02 --> P07[PRD-07 Audit/Notify/API]
  P07 --> P08[PRD-08 AI platform]
  P08 --> P09[PRD-09 AI-01]
  P08 --> P11[PRD-11 AI-03]
  P11 -. index .-> P10[PRD-10 AI-02]
  P06 --> P10
  P11 --> P12[PRD-12 GDPR]
  P12 --> P13[PRD-13 Beta launch]
  P05 --> P13
  P09 --> P13
  P10 --> P13
```

## Requirement ID map

Master IDs (from PRD-00 / the published product requirements) → PRD-local IDs:
FR-01–04 → PRD-02 · FR-05–09 → PRD-03 · FR-10, FR-17 → PRD-04 · FR-11–13, FR-19 → PRD-05 · FR-14–16 → PRD-06 ·
FR-18, FR-20, FR-21 → PRD-07 · FR-22 → PRD-12 · AI-01 → PRD-09 · AI-02 → PRD-10 · AI-03 → PRD-11 ·
NFR-01–12 → PRD-00 (global), with feature-specific NFRs in each PRD.
