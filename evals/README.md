# evals/

AI evaluation runner (`TaskManager.Evals`, created in PRD-08), golden datasets
(`<feature>/golden.jsonl`, synthetic data only) and reports (`reports/`). Run by `.github/workflows/evals.yml`.

| Feature | Dataset | Key thresholds (from PRD) |
| --- | --- | --- |
| AI-01 Story generation | `story-generation/golden.jsonl` | schema-valid ≥ 99%, rubric acceptance ≥ 60% |
| AI-02 Triage | `triage/golden.jsonl` | duplicate precision ≥ 80%, suggestion accuracy ≥ 50% |
| AI-03 NL search | `nl-search/golden.jsonl` | 0 leaks, groundedness ≥ 0.9, helpful ≥ 70% |
