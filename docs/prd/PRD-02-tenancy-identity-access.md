# PRD-02 — Tenancy, identity and access

| Field | Value |
| --- | --- |
| Status | In review |
| Owner | Product owner |
| Phase | Weeks 1–2 |
| Depends on | PRD-01 |
| Requirement IDs | FR-02.1 – FR-02.10 (master FR-01 – FR-04) |

## 1. Summary
Self-service sign-up creates a tenant pinned to a chosen data region; users sign in with Microsoft Entra External
ID (work-account SSO or email); roles control what they can do; tenant isolation is enforced in the app and the
database and proven by tests.

## 2. Goals and non-goals
**Goals:** zero cross-tenant access; onboarding in < 3 minutes; least-privilege roles. **Non-goals:** SCIM
provisioning, custom roles, multiple Entra tenants per TaskManager tenant, billing.

## 3. Scenarios
1. Alex signs up, names the organisation, picks **EU (West Europe)** or **UK (UK South)**, and becomes Org Admin.
2. Alex invites 5 teammates by email; they accept and land in the tenant as Members.
3. A user belonging to two tenants switches tenant from the header.
4. Alex changes a user's role and deactivates a leaver; their sessions stop working within 5 minutes.

## 4. Functional requirements
| ID | Requirement | Priority |
| --- | --- | --- |
| FR-02.1 | Sign-up flow: org name, slug (unique), data region (EU/UK; immutable after creation), accept terms + DPA. Creates Tenant and Org Admin membership in the chosen stamp; global directory records tenant → region. | Must |
| FR-02.2 | Authentication via Entra External ID (OIDC, PKCE) with work-account SSO and email one-time passcode; MSAL Angular in SPA; JWT bearer validation in API. | Must |
| FR-02.3 | `ITenantContext` resolved per request from token claim + `X-Tenant` header validated against memberships; never from body. | Must |
| FR-02.4 | Tenant isolation: `ITenantOwned` + EF global filters; SQL RLS policy using `SESSION_CONTEXT('TenantId')`; background jobs set tenant explicitly. | Must |
| FR-02.5 | Roles: Org Admin, Project Admin (per project), Member, Viewer. Authorization policies per endpoint; project membership checks. | Must |
| FR-02.6 | Invitations: email invite with 7-day expiry token; accept creates membership; resend/revoke. | Must |
| FR-02.7 | User management: list users, change role, deactivate/reactivate; deactivated users rejected within 5 min (token lifetime + membership check). | Must |
| FR-02.8 | Tenant switcher for users with multiple memberships. | Should |
| FR-02.9 | Tenant settings page: name, logo, AI settings placeholder (PRD-08), region (read-only). | Should |
| FR-02.10 | Isolation test suite: generic tests iterating all tenant-scoped endpoints with Tenant A/B fixture. | Must |

## 5. Story seeds
- S-02-01 Tenant entity, `ITenantContext`, EF filters + RLS (FR-02.3, 02.4) — isolation tests for a sample entity.
- S-02-02 Entra External ID sign-in (API + SPA) (FR-02.2).
- S-02-03 Sign-up with region selection + global directory (FR-02.1).
- S-02-04 Roles and authorization policies (FR-02.5).
- S-02-05 Invitations (FR-02.6). S-02-06 User management (FR-02.7). S-02-07 Tenant switcher + settings (FR-02.8, 02.9).
- S-02-08 Generic isolation test suite (FR-02.10).

Key criteria: Given a Tenant B user, when they request any Tenant A resource by ID, then 404 and an audit
event is written; Given a deactivated user with a valid token, when they call the API after 5 minutes, then 401.

## 6. Data model
`Tenant(Id, Name, Slug, Region, Status, CreatedAt, Settings JSON)`, `User(Id, EntraObjectId, Email, DisplayName)`,
`Membership(TenantId, UserId, Role, Status)`, `Invitation(Id, TenantId, Email, Role, TokenHash, ExpiresAt, Status)`,
global `TenantDirectory(TenantId, Slug, Region)`.

## 7. API
`POST /api/v1/signup` · `GET /api/v1/me` (memberships) · `GET/PATCH /api/v1/tenant` ·
`GET /api/v1/users` · `PATCH /api/v1/users/{id}` · `POST/GET/DELETE /api/v1/invitations` ·
`POST /api/v1/invitations/{token}/accept`.

## 8. UI
Sign-up wizard (3 steps), sign-in redirect, invite users dialog, users table with role dropdown, tenant switcher
in header, tenant settings page. Empty/loading/error states; keyboard accessible.

## 9. NFRs
Invite tokens hashed (SHA-256), single use; rate-limit sign-up and invitations; RLS enabled in all environments;
email via Azure Communication Services in-region.

## 11. Test plan
Isolation suite in CI (blocking); authz matrix tests per role; e2e: sign-up → invite → accept.

## 12. Telemetry
`tenant_created{region}`, `invitation_sent/accepted`, `signin_failed{reason}`.

## 13. Open questions
- [ ] Allow self-service sign-up publicly during beta, or invite-only with an allow-list?
- [ ] Email provider: Azure Communication Services Email (EU data location) — confirm.
