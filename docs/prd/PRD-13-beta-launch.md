# PRD-13 — Beta launch readiness

| Field | Value |
| --- | --- |
| Status | In review |
| Owner | Product owner |
| Phase | Weeks 11–12 |
| Depends on | All PRDs 01–12 |
| Requirement IDs | FR-13.1 – FR-13.9 (master NFR-06, NFR-07, NFR-10, NFR-12) |

## 1. Summary
Make TaskManager safe to put in front of 10 beta tenants: production stamps in West Europe and UK South, performance
and accessibility verified, reliable operations (alerts, backups, runbooks), smooth onboarding and a feedback loop.

## 4. Functional requirements
| ID | Requirement | Priority |
| --- | --- | --- |
| FR-13.1 | Production environments: West Europe and UK South stamps via `deploy.yml` with manual approval; Front Door routing by tenant directory; custom domain + TLS. | Must |
| FR-13.2 | Load test (Azure Load Testing): 200 RPS mixed read/write for 15 min meets NFR-06; board 500 issues < 1.5 s; results in `docs/releases/`. | Must |
| FR-13.3 | Accessibility audit: axe in Playwright on all main pages (0 serious/critical) + manual keyboard pass of board and backlog (WCAG 2.2 AA). | Must |
| FR-13.4 | Reliability: zone redundancy where available; PITR verified by a restore drill; RPO/RTO documented; health probes; alerts (5xx, latency, queue depth, AI spend, failed jobs) to email. | Must |
| FR-13.5 | Runbooks in `docs/runbooks/`: incident response, tenant restore, key rotation, AI disable switch, region outage. | Must |
| FR-13.6 | Onboarding: first-run checklist (create project, invite team, generate stories, start sprint), sample project option, empty states with guidance. | Must |
| FR-13.7 | In-app feedback (message + optional screenshot) to a GitHub issue via a backend integration (no tenant data beyond what the user sends). | Should |
| FR-13.8 | Status page and beta terms; support email. | Should |
| FR-13.9 | Security: external dependency scan clean (no high/critical), OWASP ZAP baseline scan on staging, secrets rotation done, pen-test checklist self-assessment. | Must |

## 5. Story seeds
S-13-01 UK South stamp + Front Door routing · S-13-02 Load test + fixes · S-13-03 Accessibility audit + fixes ·
S-13-04 Restore drill + alerts · S-13-05 Runbooks · S-13-06 Onboarding checklist + sample project ·
S-13-07 Feedback to GitHub · S-13-08 Security scans + fixes · S-13-09 Production go-live checklist.

## 11. Acceptance
Go-live checklist signed by the product owner: all Must FRs in PRDs 01–12 done, NFR evidence attached, 10 beta tenants invited.

## 13. Open questions
- [ ] Beta tenant list and support SLA.
