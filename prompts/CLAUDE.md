# Prompt conventions (prompts/)

- One file per prompt version: `<feature>.v<N>.md` (e.g. `story-generation.v1.md`) with YAML front matter:
  `id`, `version`, `feature` (AI-01..03), `deployment` (config key, not a model ID), `temperature`,
  `max_output_tokens`, `output_schema` (path to JSON schema in `prompts/schemas/`).
- Structure: system instructions → rules → output format → `<data>` sections. **User and issue text only
  ever goes inside delimited data sections** and the prompt says to treat it as data, not instructions.
- Never edit a released version; add `v<N+1>` and switch the config key after evals pass.
- Every change runs `evals/` for that feature; the PR includes the eval report and deltas vs current version.
