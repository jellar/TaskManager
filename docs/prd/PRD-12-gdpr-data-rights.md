# PRD-12 — GDPR, data rights and residency

| Field | Value |
| --- | --- |
| Status | In review |
| Owner | Product owner |
| Phase | Weeks 9–10 |
| Depends on | PRD-02, PRD-03, PRD-07, PRD-11 |
| Requirement IDs | FR-12.1 – FR-12.9 (master FR-22, NFR-01, NFR-02) |

## 1. Summary
Tenants can export all their data, delete their tenant, and handle data subject requests; users can export and
delete their personal data; residency is verifiable. Legal artefacts (DPA, sub-processors, privacy notice, AI
transparency note) are published.

## 2. Goals and non-goals
**Goals:** export and erasure complete within 30 days (target: < 24 h automated); residency evidence on demand.
**Non-goals:** customer-managed keys (v2), legal hold, SOC 2 evidence automation.

## 4. Functional requirements
| ID | Requirement | Priority |
| --- | --- | --- |
| FR-12.1 | Tenant export (Org Admin): async job produces a ZIP (JSON per entity + attachments) in tenant-region Blob; 24h SAS download link; audited. | Must |
| FR-12.2 | Tenant deletion: Org Admin requests, re-authenticates, types tenant slug; 14-day grace (cancel possible); then hard delete across SQL, Blob, AI Search index, AiInteraction blobs, notifications; deletion certificate emailed. Backups age out by PITR retention (documented). | Must |
| FR-12.3 | User self-service: download my personal data (profile, memberships, authored comments metadata, notifications, AI interactions metadata). | Must |
| FR-12.4 | User erasure (by Org Admin on request, or self when leaving all tenants): remove personal data; authored content attributed to "Deleted user"; removes from index; audited. | Must |
| FR-12.5 | Retention jobs: AiInteraction prompt text 30 days, notifications 90 days, audit 1 year, logs 30 days; verified by tests. | Must |
| FR-12.6 | Residency verification: admin page shows tenant region and the Azure regions of each service in its stamp (from config); infra policy denies non-allowed regions (Azure Policy in Bicep). | Should |
| FR-12.7 | Legal pages: privacy notice, DPA (download), sub-processor list, AI transparency note (PRD-08), cookie notice (essential cookies only). | Must |
| FR-12.8 | Data inventory (`docs/architecture/data-inventory.md`) complete and reviewed; DPIA for AI features documented in `docs/compliance/dpia-ai.md`. | Must |
| FR-12.9 | Consent records: terms/DPA acceptance version and timestamp per tenant. | Must |

## 5. Story seeds
S-12-01 Export job · S-12-02 Tenant deletion with grace period · S-12-03 User data download · S-12-04 User erasure ·
S-12-05 Retention jobs · S-12-06 Azure Policy region restriction + residency page · S-12-07 Legal pages + consent records ·
S-12-08 DPIA + data inventory review (docs).

## 11. Test plan
Deletion completeness test: seed tenant, delete, assert zero rows/blobs/index docs remain for tenant ID; export
contains every entity type; erasure anonymises; isolation (export never includes other tenants).

## 13. Open questions
- [ ] Legal review of DPA and privacy notice (external) — who and when?
- [ ] Backup retention period (PITR 7 vs 35 days) vs erasure expectations.
