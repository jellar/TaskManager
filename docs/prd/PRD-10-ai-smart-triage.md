# PRD-10 — AI-02 Smart triage

| Field | Value |
| --- | --- |
| Status | In review |
| Owner | Product owner |
| Phase | Weeks 7–8 |
| Depends on | PRD-03, PRD-06, PRD-08, PRD-11 (embedding index; S-11-01/02 first) |
| Requirement IDs | FR-10.1 – FR-10.8 (master AI-02) |

## 1. Summary
When an issue is created (or on demand), TaskManager suggests priority, labels/component, an assignee and up to
three likely duplicates, each with a one-line reason. People accept with one click or override; nothing is auto-applied in MVP.

## 2. Goals and non-goals
**Goals:** ≥ 50% of suggestions accepted; duplicate precision ≥ 80%; suggestions visible < 4 s after create.
**Non-goals:** auto-apply (v1.1), auto-closing duplicates, cross-project duplicates, SLA routing.

## 3. Scenarios
1. A member files bug "Checkout fails with Amex". Within 4 s the issue shows chips: Priority **High**, labels
   `payments`, `checkout`, assignee **Dev** ("fixed 3 similar issues"), duplicates PAY-88 (0.91), PAY-102 (0.87).
2. Sam clicks "Accept all" except assignee; picks Ana instead. Outcomes logged.
3. Sam marks PAY-88 as the duplicate → link "duplicates" created (PRD-03).

## 4. Functional requirements
| ID | Requirement | Priority |
| --- | --- | --- |
| FR-10.1 | Trigger: async on `IssueCreated` (Worker) for Bug/Story/Task; manual "Suggest triage" button; re-run when title/description change significantly (> 30% edit distance), max 3 runs per issue. | Must |
| FR-10.2 | Duplicate detection: embedding of title + description (via gateway) → vector query in AI Search filtered by tenant + project + not Done-older-than-90-days; top 3 with similarity ≥ 0.85 (configurable). | Must |
| FR-10.3 | Priority + labels: chat-mini deployment, prompt `triage.v1.md`, inputs = issue text, project label vocabulary, priority definitions, 5 nearest similar issues' (priority, labels); output schema `triage.schema.json` with `reason` per field and confidence. Only existing labels allowed. | Must |
| FR-10.4 | Assignee suggestion (non-LLM): score project members by recent resolved similar issues (from nearest neighbours) and current open load; top 1 with reason. Excludes deactivated users. | Must |
| FR-10.5 | Suggestions stored as `TriageSuggestion` (pending/accepted/rejected per field) and shown as chips on issue detail and in a "Needs triage" list view. | Must |
| FR-10.6 | Accept/override per field or "Accept all"; applying goes through normal issue update (authz, workflow rules, history "via AI suggestion"). | Must |
| FR-10.7 | Mark-as-duplicate from suggestion creates link and optionally transitions to a Done status. | Should |
| FR-10.8 | Golden dataset ≥ 50 issues across 3 synthetic projects with known duplicates/labels/priority. | Must |

## 5. Story seeds
S-10-01 Triage prompt + schema + dataset + metrics · S-10-02 Duplicate detection service · S-10-03 Priority/label suggestion via gateway ·
S-10-04 Assignee scoring · S-10-05 Worker trigger + TriageSuggestion store · S-10-06 Chips UI + accept/override ·
S-10-07 Needs-triage view · S-10-08 Mark duplicate.

## 10. Thresholds
Duplicate precision@3 ≥ 80%; priority exact-match ≥ 60%; label F1 ≥ 0.6; assignee top-1 hit ≥ 40%;
p95 end-to-end < 4 s after create; zero suggestions referencing issues from other projects/tenants.

## 11. Test plan
Scoring unit tests; isolation of vector queries (tenant/project filters mandatory — test with seeded identical text in tenant B);
evals in CI; e2e: create bug → chips appear → accept.

## 13. Open questions
- [ ] Should triage run for issues created via API/PAT too? (default: yes)
