# PRD-06 — Workflows and custom fields

| Field | Value |
| --- | --- |
| Status | In review |
| Owner | Product owner |
| Phase | Weeks 5–6 |
| Depends on | PRD-03 |
| Requirement IDs | FR-06.1 – FR-06.8 (master FR-14 – FR-16) |

## 1. Summary
Project Admins tailor each project: their own statuses grouped into To Do / In Progress / Done, allowed transitions
with simple rules, and custom fields (text, number, date, single/multi select, user) on issues.

## 2. Goals and non-goals
**Goals:** customise a workflow in < 2 minutes without breaking existing issues. **Non-goals:** workflow sharing
across projects, scripted automations/post-functions, per-issue-type workflows, field-level permissions.

## 3. Scenarios
1. Priya adds a "Code Review" status (In Progress category) between In Progress and Done; the board gets a column.
2. Priya restricts Done so only the assignee or a Project Admin can close, and requires "Resolution" field.
3. Priya adds a "Customer" single-select field (Acme, Globex) and a "Release date" date field; they appear on
   issue detail, filters (PRD-04) and bulk edit.
4. Priya deletes a status that still has 14 issues; she must map them to another status first.

## 4. Functional requirements
| ID | Requirement | Priority |
| --- | --- | --- |
| FR-06.1 | Workflow editor: add/rename/reorder/delete statuses; each has a category (ToDo/InProgress/Done) and colour. ≤ 15 statuses. | Must |
| FR-06.2 | Transitions: allowed from→to pairs (default: all); visual matrix editor. | Must |
| FR-06.3 | Transition rules: required fields on enter; restrict who may transition (assignee, Project Admin, any member). | Should |
| FR-06.4 | Status deletion with migration mapping for existing issues (bulk, audited). | Must |
| FR-06.5 | Custom field definitions per project: name, type (text, number, date, single select, multi select, user), required flag, options with order, description. ≤ 30 fields. | Must |
| FR-06.6 | Custom field values on issues stored in `Issue.CustomFields` JSON; validated server-side against definitions; filterable (computed columns / JSON indexes for selects). | Must |
| FR-06.7 | Custom fields render on issue detail, create dialog, list columns, filters and bulk edit. | Must |
| FR-06.8 | Workflow/field changes are versioned and audited; changes broadcast to open boards. | Should |

## 5. Story seeds
S-06-01 Status management API + UI · S-06-02 Transition matrix + enforcement · S-06-03 Transition rules ·
S-06-04 Status delete with mapping · S-06-05 Custom field definitions · S-06-06 Field values + validation ·
S-06-07 Fields in detail/create/list/filter/bulk edit.

## 6. Data model
`Workflow(Id, ProjectId, Version)`, `Status(Id, WorkflowId, Name, Category, Color, Order)`,
`Transition(WorkflowId, FromStatusId, ToStatusId, Rules JSON)`,
`CustomFieldDefinition(Id, TenantId, ProjectId, Key, Name, Type, Required, Options JSON, Order, Archived)`.

## 7. API
`GET/PUT /api/v1/projects/{key}/workflow` · `POST /api/v1/projects/{key}/workflow/statuses/{id}:delete` (with mapping) ·
`/api/v1/projects/{key}/fields` CRUD · `POST /api/v1/issues/{id}/transitions` (enforces rules; 409 with reasons).

## 9. NFRs
Changing workflow must not lock the Issue table for > 1 s; archived fields keep values for history.

## 11. Test plan
Transition enforcement matrix tests; required-field rule; status delete migration; custom field validation per type;
isolation; e2e: add status → appears on board → move card.

## 13. Open questions
- [ ] Per-issue-type workflows needed before v2?
