# PRD-05 — Sprints, Scrum board, reports and real-time updates

| Field | Value |
| --- | --- |
| Status | In review |
| Owner | Product owner |
| Phase | Weeks 5–6 |
| Depends on | PRD-03, PRD-04 |
| Requirement IDs | FR-05.1 – FR-05.9 (master FR-11 – FR-13, FR-19) |

## 1. Summary
Teams plan sprints from the backlog, run them on a Scrum board with drag-and-drop transitions and quick filters,
track progress with burndown and velocity charts, and see teammates' changes live.

## 2. Goals and non-goals
**Goals:** plan a 2-week sprint in < 5 minutes; board loads < 1.5 s for 500 issues; live updates < 2 s.
**Non-goals:** Kanban boards/WIP limits, multiple boards per project, cumulative flow, sprint reports export.

## 3. Scenarios
1. Sam creates Sprint 1 (goal, 2 weeks), drags 12 stories in, sees committed points vs last 3 sprints' average velocity, starts it.
2. Dev drags PAY-12 to "In Progress"; Priya's open board updates within 2 s.
3. Sam completes the sprint; 2 unfinished issues move to the next sprint or backlog (user choice).
4. Sam opens burndown (points remaining per day) and velocity (last 6 sprints committed vs completed).

## 4. Functional requirements
| ID | Requirement | Priority |
| --- | --- | --- |
| FR-05.1 | Sprints: create (name, goal, start/end), edit, delete (if not started); one active sprint per project in MVP. | Must |
| FR-05.2 | Sprint planning in backlog view: sprint containers, drag issues in/out, committed points vs capacity hint (avg velocity of last 3). | Must |
| FR-05.3 | Start sprint (snapshot committed scope + points) and complete sprint (carry over unfinished to next sprint or backlog). | Must |
| FR-05.4 | Scrum board: columns = workflow statuses grouped by category; cards show key, title, type, priority, assignee avatar, points; drag-and-drop transitions respecting workflow rules (PRD-06); keyboard alternative. | Must |
| FR-05.5 | Quick filters on board: only my issues, recently updated, by assignee, by label/epic. | Must |
| FR-05.6 | Burndown chart: remaining points per day vs ideal line; scope changes marked. | Must |
| FR-05.7 | Velocity chart: committed vs completed points, last 6 sprints. | Must |
| FR-05.8 | Real-time: SignalR hub; groups `tenant:{id}:project:{id}` and `issue:{id}`; events from outbox (IssueUpdated, IssueMoved, CommentAdded); client reconciles by version. | Should |
| FR-05.9 | Sprint history snapshots for reporting (`SprintSnapshot` daily via Worker). | Must |

## 5. Story seeds
S-05-01 Sprint CRUD · S-05-02 Planning UI · S-05-03 Start/complete sprint · S-05-04 Board read model + UI ·
S-05-05 Board drag-and-drop transitions · S-05-06 Quick filters · S-05-07 Snapshots + burndown · S-05-08 Velocity ·
S-05-09 SignalR real-time.

## 6. Data model
`Sprint(Id, TenantId, ProjectId, Name, Goal, StartDate, EndDate, State, CommittedPoints)`,
`SprintSnapshot(SprintId, Date, RemainingPoints, CompletedPoints, ScopePoints)`.

## 7. API
`/api/v1/projects/{key}/sprints` CRUD · `POST …/sprints/{id}:start` · `POST …/sprints/{id}:complete` ·
`GET /api/v1/projects/{key}/board?sprintId=` · `GET …/reports/burndown?sprintId=` · `GET …/reports/velocity` · SignalR `/hubs/realtime`.

## 9. NFRs
Board endpoint returns a denormalized read model in one query; SignalR connection authorised per group join
(membership check); charts accessible (data table alternative).

## 11. Test plan
Isolation on SignalR (tenant B cannot join tenant A groups); start/complete edge cases; burndown correctness tests
with fixed clock; e2e: plan → start → move card → complete.

## 13. Open questions
- [ ] Should incomplete sub-tasks block sprint completion?
