# PRD-07 — Audit log, notifications and public API

| Field | Value |
| --- | --- |
| Status | In review |
| Owner | Product owner |
| Phase | Weeks 5–6 (audit, notifications), 11–12 (public API) |
| Depends on | PRD-02, PRD-03 |
| Requirement IDs | FR-07.1 – FR-07.9 (master FR-18, FR-20, FR-21) |

## 1. Summary
Users are notified in-app and by email about assignments, mentions and status changes; Org Admins get an
exportable audit log of admin, permission and AI actions; developers get a versioned REST API with personal access tokens.

## 2. Goals and non-goals
**Goals:** notifications delivered < 30 s; audit covers 100% of admin/permission/AI actions. **Non-goals:**
webhooks, Slack/Teams, OAuth apps for third parties, digest scheduling beyond daily.

## 4. Functional requirements
| ID | Requirement | Priority |
| --- | --- | --- |
| FR-07.1 | Notification events: assigned to me, mentioned, status change on issues I watch/reported, comment on watched issue, sprint started/completed (project members). | Must |
| FR-07.2 | Watchers: reporter and assignee auto-watch; watch/unwatch button. | Must |
| FR-07.3 | In-app notification centre (bell, unread count via SignalR, mark read/all read). | Must |
| FR-07.4 | Email notifications via Azure Communication Services (in-region), batched per user per 5 min; per-user preferences (immediate, daily digest, off) per event type; unsubscribe link. | Must |
| FR-07.5 | Audit log: append-only records of sign-in failures, role/membership changes, project/workflow/field changes, data exports/deletions, AI settings changes and AI interactions (metadata only). | Must |
| FR-07.6 | Audit UI for Org Admin: filter by actor, action, date; export CSV (async, Blob, 24h SAS link). | Must |
| FR-07.7 | Personal access tokens: create (name, expiry ≤ 1 year, scopes read/write), list, revoke; hashed storage; shown once. | Should |
| FR-07.8 | Public REST API = the `/api/v1` surface with OpenAPI docs page; PAT auth; rate limit 100 req/min per token. | Should |
| FR-07.9 | API docs published (Scalar/Swagger UI) with examples. | Should |

## 5. Story seeds
S-07-01 Notification pipeline (outbox → Worker → Notification) · S-07-02 Watchers · S-07-03 In-app notification centre ·
S-07-04 Email + preferences · S-07-05 Audit log writer · S-07-06 Audit UI + CSV export · S-07-07 PATs ·
S-07-08 Public API auth + rate limiting + docs.

## 6. Data model
`Notification(Id, TenantId, UserId, Type, EntityRef, Payload JSON, ReadAt, CreatedAt)`, `Watcher(IssueId, UserId)`,
`NotificationPreference(UserId, TenantId, EventType, Channel, Mode)`, `AuditEvent(Id, TenantId, ActorId, Action, Target, Metadata JSON, Ip, At)` (append-only; SQL ledger table considered),
`PersonalAccessToken(Id, TenantId, UserId, Name, Hash, Scopes, ExpiresAt, LastUsedAt, RevokedAt)`.

## 9. NFRs
Audit retention 1 year; no issue content in emails beyond title (privacy); PATs never logged.

## 11. Test plan
Notification fan-out correctness; preferences honoured; audit immutability (no update/delete API); PAT scope enforcement;
isolation for notifications, audit and tokens.

## 13. Open questions
- [ ] Audit retention: 1 year enough for SOC 2 later?
