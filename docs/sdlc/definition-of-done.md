# Definition of Ready and Definition of Done

## Definition of Ready (story may enter `/implement-story`)

- [ ] Story has ID `S-XX-NN`, links to its PRD requirement(s) `FR-XX.n`.
- [ ] User story statement and **Given/When/Then** acceptance criteria are testable.
- [ ] Dependencies (other stories) are merged or explicitly stubbed.
- [ ] Design note section exists for the story (API, data, UI) or the story is marked "no design needed".
- [ ] Estimate ≤ 3 points (larger stories are split).
- [ ] Open questions are resolved or recorded as assumptions approved by the human.

## Definition of Done (PR may be merged)

**Code**
- [ ] Implements every acceptance criterion; nothing beyond the story's scope.
- [ ] Follows `CLAUDE.md` and nested conventions; no new analyzer warnings.
- [ ] No secrets, hardcoded endpoints or model IDs; config via options pattern.

**Tests**
- [ ] Each acceptance criterion has at least one automated test tagged with the story ID.
- [ ] New/changed endpoints have a cross-tenant isolation test and an authorization test.
- [ ] UI changes have component tests; user journeys touched have a Playwright test.
- [ ] AI stories: eval suite passes PRD thresholds; prompt version bumped if changed.
- [ ] `dotnet test` and `npm test` pass locally and in CI.

**Security and compliance**
- [ ] `/verify` security checklist complete: authz, input validation, tenant scoping, residency.
- [ ] Personal data added? → listed in `docs/architecture/data-inventory.md` with retention.

**Docs and traceability**
- [ ] OpenAPI spec regenerated; Angular client regenerated if API changed.
- [ ] Backlog checkbox ticked; PRD status updated when its last story merges.
- [ ] Design note / ADR updated if the implementation diverged.
- [ ] PR uses the template, lists assumptions, and links the issue (`Closes #N`).

**Review**
- [ ] Claude review comments addressed or answered.
- [ ] Human approval.
