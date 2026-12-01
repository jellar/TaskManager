# PRD-04 — Backlog and structured search

| Field | Value |
| --- | --- |
| Status | In review |
| Owner | Product owner |
| Phase | Weeks 3–4 |
| Depends on | PRD-03 |
| Requirement IDs | FR-04.1 – FR-04.7 (master FR-10, FR-17) |

## 1. Summary
A ranked product backlog with drag-and-drop ordering, bulk edit and fast structured filters that users can save.
The filter model is also the target format for AI-03's natural-language-to-filter translation (PRD-11).

## 2. Goals and non-goals
**Goals:** reorder 1,000-issue backlog smoothly; filter results < 500 ms p95. **Non-goals:** full query language
(JQL-like text), cross-project dashboards, NL search (PRD-11).

## 3. Scenarios
1. Priya drags a story to the top of the backlog; order persists for everyone.
2. Sam filters "Bugs, priority High+, unassigned" and saves it as "Bug triage".
3. Priya selects 8 issues and bulk-sets the label `checkout` and assignee.

## 4. Functional requirements
| ID | Requirement | Priority |
| --- | --- | --- |
| FR-04.1 | Backlog view: issues not in an active/closed sprint, ordered by `Rank` (LexoRank-style string); epics shown as a filter panel. | Must |
| FR-04.2 | Reorder via drag-and-drop and keyboard (move up/down/top/bottom); single-row rank update, rebalance job when ranks get long. | Must |
| FR-04.3 | Bulk edit (≤ 100 issues): status, assignee, labels, priority, sprint, epic; all-or-nothing with per-item validation errors. | Must |
| FR-04.4 | Structured filter model `IssueFilter` (JSON): project(s), type, status/category, assignee (incl. me/unassigned), reporter, labels, priority, sprint, epic, text contains, created/updated ranges, custom fields (PRD-06). | Must |
| FR-04.5 | Issue list/search view with sortable columns and cursor pagination using `IssueFilter`. | Must |
| FR-04.6 | Saved filters: personal or shared with the project; rename/delete. | Must |
| FR-04.7 | URL reflects filter state (shareable links). | Should |

## 5. Story seeds
S-04-01 Rank model + backlog API · S-04-02 Backlog UI with drag-and-drop + keyboard · S-04-03 `IssueFilter` + search API ·
S-04-04 Issue list UI with filters · S-04-05 Saved filters · S-04-06 Bulk edit.

## 6. Data model
`Issue.Rank` (varchar, indexed with `(TenantId, ProjectId, Rank)`), `SavedFilter(Id, TenantId, ProjectId?, OwnerId, Name, Filter JSON, Shared)`.

## 7. API
`GET /api/v1/projects/{key}/backlog` · `POST /api/v1/issues/{id}/rank` (`before`/`after` IDs) ·
`POST /api/v1/issues:search` (body `IssueFilter`, cursor) · `POST /api/v1/issues:bulkUpdate` · `/api/v1/saved-filters` CRUD.

## 9. NFRs
Search uses SQL with appropriate indexes (no AI Search here); text contains uses SQL full-text index; p95 < 500 ms at 10k issues/project.

## 11. Test plan
Rank ordering under concurrent moves; bulk edit partial-failure rollback; isolation on search (tenant B filter never returns A);
perf test with 10k seeded issues.

## 13. Open questions
- [ ] Is a text query language (JQL-like) wanted post-MVP, or will NL search (AI-03) cover it?
