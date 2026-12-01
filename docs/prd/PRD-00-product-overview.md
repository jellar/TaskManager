# PRD-00 — TaskManager product overview

| Field | Value |
| --- | --- |
| Status | Approved |
| Owner | Product owner |
| Phase | All (12-week MVP) |
| Depends on | — |

## 1. Summary
TaskManager is a multi-tenant SaaS work tracker for small and mid-size software teams, comparable to
JIRA, built by one developer with AI agents in 12 weeks. It ships Scrum work tracking with custom
workflows and fields, plus three AI features — story generation (AI-01), smart triage (AI-02) and
natural-language search (AI-03) — on C#/.NET, Angular and Azure, with all tenant data kept in EU/UK regions.

## 2. Problem and vision
Teams lose hours each sprint writing tickets, triaging incoming issues and hunting for status. Existing tools
sell AI as an add-on and treat EU residency as enterprise-only. **Vision:** a work tracker where AI drafts the
tickets, routes the incoming issues and answers questions about the backlog — and a human approves every AI change.

## 3. Goals (MVP)
- A team can sign up, create a project, plan and run a sprint in under 15 minutes.
- Each AI feature used in ≥ 30% of active projects within 4 weeks of launch.
- ≥ 60% of AI-drafted stories accepted with only minor edits.
- 100% of tenant data and AI processing stays in the tenant's EU/UK region.
- Delivered through the AI SDLC (`docs/sdlc/ai-sdlc.md`) by one developer in 12 weeks.

## 4. Non-goals (MVP)
Kanban boards with WIP limits; GitHub/Azure DevOps/Teams/Slack integrations and webhooks; native mobile apps;
offline mode; time tracking; portfolio/roadmap views; billing automation; US or on-prem hosting.

## 5. Personas
| Persona | Tenant role | Primary need | Main AI feature |
| --- | --- | --- | --- |
| Priya, Product Owner | Project Admin | Turn ideas into a groomed backlog fast | AI-01 |
| Dev, Software Engineer | Member | Know what to work on; find context quickly | AI-03 |
| Sam, Scrum Master | Project Admin | Plan sprints, keep the board healthy | AI-02 |
| Alex, Tenant Admin | Org Admin | Onboard users; control security, AI and data | AI controls |

## 6. Feature map (one PRD per area)
| PRD | Area | Master requirement IDs | Roadmap phase |
| --- | --- | --- | --- |
| [PRD-01](PRD-01-platform-foundation.md) | Platform foundation and DevEx | NFR-04, 06–09 | Weeks 1–2 |
| [PRD-02](PRD-02-tenancy-identity-access.md) | Tenancy, identity and access | FR-01–04 | Weeks 1–2 |
| [PRD-03](PRD-03-projects-issues.md) | Projects and issues | FR-05–09 | Weeks 3–4 |
| [PRD-04](PRD-04-backlog-filters.md) | Backlog and structured search | FR-10, FR-17 | Weeks 3–4 |
| [PRD-05](PRD-05-sprints-board-reports.md) | Sprints, Scrum board, reports, real-time | FR-11–13, FR-19 | Weeks 5–6 |
| [PRD-06](PRD-06-workflows-custom-fields.md) | Workflows and custom fields | FR-14–16 | Weeks 5–6 |
| [PRD-07](PRD-07-audit-notifications-api.md) | Audit log, notifications, public API | FR-18, FR-20, FR-21 | Weeks 5–6, 11–12 |
| [PRD-08](PRD-08-ai-platform-gateway.md) | AI platform: gateway, guardrails, evals | NFR-03, NFR-11 | Weeks 7–8 |
| [PRD-09](PRD-09-ai-story-generation.md) | AI-01 Story generation | AI-01 | Weeks 7–8 |
| [PRD-10](PRD-10-ai-smart-triage.md) | AI-02 Smart triage | AI-02 | Weeks 7–8 |
| [PRD-11](PRD-11-ai-nl-search.md) | AI-03 Natural-language search | AI-03 | Weeks 9–10 |
| [PRD-12](PRD-12-gdpr-data-rights.md) | GDPR, data rights and residency | FR-22, NFR-01–02 | Weeks 9–10 |
| [PRD-13](PRD-13-beta-launch.md) | Beta launch readiness | NFR-06, 07, 10, 12 | Weeks 11–12 |

## 7. Global non-functional requirements
| ID | Category | Requirement |
| --- | --- | --- |
| NFR-01 | Residency | All data, AI deployments, indexes and backups in West Europe or UK South per tenant choice; DR pairs stay in EU (North Europe) or UK (UK West). |
| NFR-02 | GDPR | DPA + sub-processor list; DSAR and erasure within 30 days; records of processing. |
| NFR-03 | Responsible AI | Opt-out per tenant/project; human-in-the-loop; AI labelling; no training on customer data; content safety; transparency note. |
| NFR-04 | Security | OWASP ASVS L2; TLS 1.2+; encryption at rest; Key Vault; managed identities. |
| NFR-05 | Isolation | Automated cross-tenant tests through API, SignalR, search and AI paths gate every release. |
| NFR-06 | Performance | Non-AI API p95 < 300 ms at 200 RPS; board < 1.5 s for 500 issues. |
| NFR-07 | Availability | 99.9% monthly; RPO 15 min; RTO 4 h. |
| NFR-08 | Scalability | 100 tenants / 5,000 users at MVP. |
| NFR-09 | Observability | OpenTelemetry → App Insights; tenant ID on every log; AI cost dashboards; alerts. |
| NFR-10 | Accessibility | WCAG 2.2 AA; full keyboard support on board/backlog. |
| NFR-11 | Cost | Beta run cost < ~£500/month; per-tenant AI spend caps. |
| NFR-12 | Browsers | Latest two Edge/Chrome/Firefox/Safari; ≥ 1024 px; mobile view-only. |

## 8. Success metrics (MVP + 8 weeks)
| Metric | Target |
| --- | --- |
| Beta tenants onboarded | 25 |
| Weekly active users per tenant | ≥ 5 |
| AI-01 draft acceptance | ≥ 60% |
| AI-02 suggestion acceptance | ≥ 50% |
| AI-03 answers rated helpful | ≥ 70% |
| API p95 (non-AI) | < 300 ms |
| Availability | 99.9% |

## 9. Open questions
- [ ] Final product name and domain.
- [ ] Pricing after beta; is AI included or an add-on?
- [ ] UK South stamp at launch or EU stamp with consent first?
- [ ] JIRA import for beta tenants?
