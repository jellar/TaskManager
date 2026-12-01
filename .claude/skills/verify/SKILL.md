---
name: verify
description: Stage 4 (Verify) of the TaskManager AI SDLC. Checks the current branch against its story — test coverage of acceptance criteria, code review, security and tenant-isolation review, and AI evals for AI features — and produces a verification report for the PR.
argument-hint: "[S-XX-NN]"
---

# /verify $ARGUMENTS

Determine the story ID from `$ARGUMENTS` or the branch name. Then run these in parallel where possible:

1. **test-engineer** subagent: map acceptance criteria → tests; add missing tests; run suites.
2. **code-reviewer** subagent: review `git diff origin/main...HEAD` against the story.
3. **security-reviewer** subagent: checklist review; PASS/FAIL.
4. If the diff touches `prompts/`, `AiGateway`, or any `Features/Ai*` folder: **ai-evaluator** subagent runs
   the feature's eval suite and compares with the previous prompt version.

Fix every Must-fix / Blocker / High finding (re-run the affected checks after fixing). Do not weaken tests
or thresholds to pass.

Produce this report (it goes into the PR body under "Verification"):

| Check | Result | Notes |
| --- | --- | --- |
| Acceptance criteria covered | n/n | test names |
| Build / format / tests | ✅/❌ | |
| Isolation tests | ✅/❌ | count |
| Code review | Must-fix: 0 | remaining Should-fix listed |
| Security review | PASS/FAIL | |
| AI evals | PASS/FAIL/N/A | metric vs threshold |
