# ADR-0005: Single AiGateway for all AI calls

- Status: Accepted
- Date: 2026-12-01
- Deciders: Product owner
- Related: PRD-08, NFR-03

## Context
AI features need consistent guardrails: tenant opt-out, quotas, content safety, prompt injection defence,
structured output validation, telemetry and cost control.

## Options considered
1. **Each feature calls Azure OpenAI directly** — fast to start; guardrails duplicated and drift.
2. **One `IAiGateway` in Infrastructure built on Microsoft.Extensions.AI** — central policy pipeline.

## Decision
Option 2. Pipeline: check tenant/project AI settings → quota → Prompt Shields → render versioned prompt
from `prompts/` → model call (deployment from config) → Content Safety on output → JSON schema validation
→ log `AiInteraction`. Architecture test forbids OpenAI SDK use outside `Infrastructure/Ai`.

## Consequences
- New AI features are mostly prompt + schema + UI. Model swaps are config changes.
