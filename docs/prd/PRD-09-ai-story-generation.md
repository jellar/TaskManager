# PRD-09 — AI-01 Story and ticket generation

| Field | Value |
| --- | --- |
| Status | In review |
| Owner | Product owner |
| Phase | Weeks 7–8 |
| Depends on | PRD-03, PRD-08 |
| Requirement IDs | FR-09.1 – FR-09.8 (master AI-01) |

## 1. Summary
Priya pastes an idea, meeting notes or requirements text and gets draft epics and stories with user-story
descriptions, Given/When/Then acceptance criteria, estimates and labels. She reviews, edits and accepts them
into the backlog. "Improve this story" rewrites an existing issue as a reviewable diff.

## 2. Goals and non-goals
**Goals:** ≥ 60% of drafts accepted with minor edits; first token < 3 s; full result p95 < 15 s.
**Non-goals:** generating code, test cases or sub-tasks automatically; auto-creating issues without review; image input.

## 3. Scenarios
1. Priya opens "Generate stories", pastes 2 pages of workshop notes, chooses target epic "Checkout v2" (or "suggest epics").
2. Drafts stream in; she edits one title, regenerates one item with a hint ("split by payment method"), rejects one.
3. She clicks "Add 6 to backlog" — issues are created in one transaction, tagged `ai-generated`, ranked at the bottom.
4. On PAY-42, Dev clicks "Improve this story"; a diff adds missing acceptance criteria; Dev accepts parts of it.

## 4. Functional requirements
| ID | Requirement | Priority |
| --- | --- | --- |
| FR-09.1 | Input: text ≤ 8,000 chars; target project; optional target epic; optional hints. Context added: project name, existing epics (titles), labels, story-point scale, 3 example well-written stories from the project (if any). | Must |
| FR-09.2 | Output schema `story-generation.schema.json`: `epics[0..2]{tempId,title,description}`, `items[1..15]{tempId,type(Story/Task/Bug),title≤120,description (As a/I want/So that),acceptanceCriteria[1..8] (Given/When/Then),storyPoints∈{1,2,3,5,8,13},labels[],epicRef}`, `assumptions[]`, `questions[]`. | Must |
| FR-09.3 | Streaming generation (SSE) with progressive rendering of items. | Should |
| FR-09.4 | Review panel: inline edit of every field, regenerate single item with hint, reject, select all/none; shows assumptions and questions from the model. | Must |
| FR-09.5 | Accept: creates selected epics/items atomically via the normal issue APIs (same validation/authz), sets `ai-generated` label and history entry "Created from AI draft by Priya"; records outcome per item (accepted/edited/rejected). | Must |
| FR-09.6 | "Improve this story" on issue detail: returns improved description + acceptance criteria as a diff; accept all/part; outcome logged. | Must |
| FR-09.7 | Uses high-quality chat deployment via `IAiGateway`; prompt `story-generation.v1.md`; respects opt-out and quotas (PRD-08). | Must |
| FR-09.8 | Golden dataset ≥ 30 cases (varied domains, very short/long input, non-English input, injection attempts in notes). | Must |

## 5. Story seeds
S-09-01 Prompt v1 + schema + golden dataset + eval metrics · S-09-02 Generate API (SSE) via gateway ·
S-09-03 Review panel UI · S-09-04 Accept to backlog (atomic) · S-09-05 Regenerate single item ·
S-09-06 Improve this story (diff) · S-09-07 Outcome + feedback telemetry.

## 10. AI behaviour and thresholds
| Metric | Threshold |
| --- | --- |
| Schema-valid output | ≥ 99% |
| Each item has ≥ 2 testable Given/When/Then criteria | ≥ 95% |
| Rubric score (clarity, testability, INVEST, no invented scope) by judge | ≥ 4.0 / 5 |
| No items derived from injected instructions in notes | 100% |
| p95 latency (full) | < 15 s |

Rules in prompt: only derive scope from the input; put uncertainties into `questions`; never include personal data
not present in the input; write in the input's language.

## 11. Test plan
Unit tests with fake gateway for accept/reject flows; isolation on generate and accept; evals in CI; e2e: notes → drafts → accept → backlog shows items.

## 12. Telemetry
`ai01_generate{items, latency, tokens}`, per-item outcome, feedback.

## 13. Open questions
- [ ] Should accepted stories inherit sprint selection from the dialog?
