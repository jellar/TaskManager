# PRD-08 — AI platform: AiGateway, guardrails and evaluation

| Field | Value |
| --- | --- |
| Status | In review |
| Owner | Product owner |
| Phase | Weeks 7–8 |
| Depends on | PRD-01, PRD-02, PRD-07 (audit) |
| Requirement IDs | FR-08.1 – FR-08.12 (master NFR-03, NFR-11) |

## 1. Summary
A single `IAiGateway` (ADR-0005) gives every AI feature consistent controls: tenant/project opt-out, quotas and
spend caps, Prompt Shields and content safety, versioned prompts, structured outputs, telemetry and feedback —
plus an evaluation runner that gates prompt changes in CI.

## 2. Goals and non-goals
**Goals:** new AI feature = prompt + schema + UI; zero AI calls for opted-out tenants; per-tenant cost visible.
**Non-goals:** fine-tuning, agentic tool use, bring-your-own-model, non-Azure models in MVP.

## 4. Functional requirements
| ID | Requirement | Priority |
| --- | --- | --- |
| FR-08.1 | Azure OpenAI resources per stamp (Bicep): regional **Standard** deployments for a chat model (high quality), a chat-mini model (low cost) and `text-embedding-3-large`; deployment names in config, accessed via managed identity. | Must |
| FR-08.2 | `IAiGateway` built on Microsoft.Extensions.AI: `CompleteStructuredAsync<T>(promptId, inputs, ct)`, `StreamAsync`, `EmbedAsync`. | Must |
| FR-08.3 | Policy pipeline: AI enabled (tenant + project + feature) → quota/spend check → Prompt Shields on user-supplied text → prompt render → model call (timeout, retry with jitter) → Content Safety on output → JSON schema validation (1 repair retry) → `AiInteraction` log. | Must |
| FR-08.4 | Prompt registry: loads `prompts/<feature>.v<N>.md` + schema; active version per feature from config; prompt hash recorded per call. | Must |
| FR-08.5 | Tenant AI settings (Org Admin): enable/disable AI globally and per feature; per-project override by Project Admin; monthly spend cap (default £20/tenant beta). | Must |
| FR-08.6 | Quotas: per-tenant tokens/month and requests/min; 429 with friendly message; admin alert at 80% and hard stop at 100%. | Must |
| FR-08.7 | `AiInteraction` record: feature, user, prompt version, deployment, tokens in/out, cost estimate, latency, outcome (accepted/edited/rejected/error), feedback; prompt/response text in Blob with 30-day lifecycle delete. | Must |
| FR-08.8 | Feedback API: thumbs up/down + optional reason on any AI output; outcome updates from feature UIs. | Must |
| FR-08.9 | AI usage dashboard for Org Admin (calls, tokens, cost, acceptance by feature); operator dashboard in App Insights. | Should |
| FR-08.10 | Eval runner `evals/TaskManager.Evals`: loads golden datasets, runs a prompt version, computes feature metrics (incl. LLM-as-judge with fixed rubric), writes markdown report, exits non-zero below thresholds; wired to `evals.yml`. | Must |
| FR-08.11 | Shared UI kit: AI suggestion panel, "AI-generated" badge, accept/edit/reject controls, feedback widget, streaming text component. | Must |
| FR-08.12 | AI transparency note page (what AI does, data use, how to opt out). | Must |

## 5. Story seeds
S-08-01 Azure OpenAI + Content Safety infra · S-08-02 Gateway core + structured output · S-08-03 Prompt registry ·
S-08-04 Guardrails (Shields, content safety, schema repair) · S-08-05 Tenant AI settings + opt-out ·
S-08-06 Quotas and spend caps · S-08-07 AiInteraction logging + feedback API · S-08-08 Eval runner + CI ·
S-08-09 AI UI kit · S-08-10 Usage dashboard + transparency note.

## 9. NFRs
No AI call path bypasses the gateway (architecture test); data never leaves the stamp region; prompts contain no
data from other tenants; gateway adds < 50 ms overhead excluding model time.

## 10. AI behaviour
Prompt-injection defence: user/issue text only inside delimited `<data>` blocks + Prompt Shields; output never
executed; model has no tools in MVP.

## 11. Test plan
Gateway unit tests with fake chat client (opt-out, quota, schema repair, safety block paths); isolation: interactions
and dashboards; eval runner self-test dataset; architecture test for SDK usage.

## 13. Open questions
- [ ] Confirm model availability/quota in West Europe and UK South (week 1 spike).
- [ ] Default spend cap per tenant during beta.
