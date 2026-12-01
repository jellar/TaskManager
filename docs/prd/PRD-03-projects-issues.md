# PRD-03 — Projects and issues

| Field | Value |
| --- | --- |
| Status | In review |
| Owner | Product owner |
| Phase | Weeks 3–4 |
| Depends on | PRD-02 |
| Requirement IDs | FR-03.1 – FR-03.11 (master FR-05 – FR-09) |

## 1. Summary
Teams create projects from a Scrum template and track work as issues (Epic, Story, Task, Bug, Sub-task) with
core fields, rich-text descriptions, comments with @mentions, attachments, links and a full activity history.

## 2. Goals and non-goals
**Goals:** fast issue create/edit (< 300 ms p95), human-readable keys (`PAY-123`), complete history.
**Non-goals:** custom fields and workflows (PRD-06), bulk import, issue templates, time tracking.

## 3. Scenarios
1. Priya creates project "Payments" (key `PAY`) from the Scrum template and adds 4 members.
2. Dev creates a Story under an Epic, sets points and assignee, adds an acceptance-criteria checklist in the description.
3. Sam comments "@Dev can you check?" — Dev gets a notification (PRD-07).
4. Dev attaches a screenshot and links the story as "blocked by PAY-88".
5. Anyone in the project opens History to see who changed status and when.

## 4. Functional requirements
| ID | Requirement | Priority |
| --- | --- | --- |
| FR-03.1 | Create/edit/archive project: name, key (2–10 uppercase letters, unique per tenant, immutable), description, lead, members with project roles. | Must |
| FR-03.2 | Scrum template seeds: issue types, default workflow (To Do → In Progress → Done; PRD-06 makes it editable), priorities (Highest…Lowest). | Must |
| FR-03.3 | Issue types: Epic, Story, Task, Bug, Sub-task; hierarchy Epic → Story/Task/Bug → Sub-task; validation of parent types. | Must |
| FR-03.4 | Issue keys `KEY-N` allocated atomically per project (no gaps on concurrent create acceptable, no duplicates required). | Must |
| FR-03.5 | Core fields: title (≤ 255), description (rich text, sanitized), status, priority, assignee, reporter, labels, story points (Fibonacci), due date, parent. | Must |
| FR-03.6 | Optimistic concurrency on update (ETag/If-Match → 412 with latest version). | Must |
| FR-03.7 | Comments: create/edit (author, 24h)/delete (author or admin), @mention picker of project members, markdown-like rich text. | Must |
| FR-03.8 | Attachments: up to 25 MB, allow-listed types, uploaded via short-lived SAS to Blob (tenant-scoped path), virus scanning via Defender for Storage; download via SAS. | Must |
| FR-03.9 | Issue links: blocks/is blocked by, duplicates/is duplicated by, relates to; shown on both issues. | Must |
| FR-03.10 | Activity history: field-level diffs from `ActivityLog`, shown newest first. | Must |
| FR-03.11 | Issue detail page and quick-create dialog (keyboard shortcut `c`). | Must |

## 5. Story seeds
S-03-01 Projects CRUD + members · S-03-02 Scrum template seeding · S-03-03 Issue create/read with keys ·
S-03-04 Issue edit with concurrency · S-03-05 Hierarchy (epics, sub-tasks) · S-03-06 Comments + mentions ·
S-03-07 Attachments · S-03-08 Issue links · S-03-09 Activity history · S-03-10 Issue detail UI + quick create.

## 6. Data model
`Project(Id, TenantId, Key, Name, Description, LeadId, NextIssueNumber, Status)`, `ProjectMember(ProjectId, UserId, Role)`,
`Issue(Id, TenantId, ProjectId, Number, Type, Title, Description, StatusId, Priority, AssigneeId, ReporterId, ParentId,
StoryPoints, DueDate, Labels, Rank, CustomFields JSON, RowVersion, CreatedAt, UpdatedAt)`, `Comment`, `Attachment`,
`IssueLink(FromIssueId, ToIssueId, LinkType)`, `ActivityLog(Id, TenantId, EntityType, EntityId, ActorId, Action, Diff JSON, At)`.
Indexes: `(TenantId, ProjectId, Number)` unique; `(TenantId, AssigneeId, StatusId)`.

## 7. API
`/api/v1/projects` (CRUD, members) · `/api/v1/projects/{key}/issues` (POST, GET) · `/api/v1/issues/{idOrKey}`
(GET, PATCH with If-Match, DELETE) · `/api/v1/issues/{id}/comments` · `/api/v1/issues/{id}/attachments`
(POST → SAS upload URL; confirm) · `/api/v1/issues/{id}/links` · `/api/v1/issues/{id}/history`.
Every change writes an `OutboxMessage` (`IssueCreated`, `IssueUpdated`, `CommentAdded`, …) for PRD-07/11.

## 8. UI
Projects list + create dialog; project settings (members); issue detail (fields panel, description editor,
comments, attachments, links, history tabs); quick create. Rich-text editor: one accessible library (decide in design).

## 9. NFRs
HTML sanitization allow-list on server; attachment path `tenants/{tenantId}/issues/{issueId}/…`; p95 < 300 ms.

## 11. Test plan
Isolation tests for every endpoint (incl. key lookup `PAY-1` across tenants → 404); concurrency 412 test;
parent-type validation; e2e: create project → issue → comment → attach.

## 12. Telemetry
`issue_created{type}`, `comment_added`, `attachment_uploaded{size_bucket}`.

## 13. Open questions
- [ ] Rich-text editor choice (e.g. Tiptap/ProseMirror vs Quill) — license and a11y.
