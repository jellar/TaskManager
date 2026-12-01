---
name: new-adr
description: Creates a new Architecture Decision Record in docs/architecture/adr/ from the template with the next number and status Proposed. Use when a design decision changes an architecture rule or picks between significant options.
argument-hint: "<decision title>"
---

# /new-adr $ARGUMENTS

1. Find the next number: highest `NNNN` in `docs/architecture/adr/` + 1.
2. Create `docs/architecture/adr/NNNN-<kebab-title>.md` from `docs/templates/adr-template.md`.
3. Fill context, options considered (at least 2, with pros/cons), decision, consequences, and the
   `CLAUDE.md` rules affected. Status: `Proposed`.
4. Add it to the ADR index in `docs/architecture/architecture.md`.
5. Tell the human: an ADR is `Proposed` and needs acceptance. Only the human changes status to `Accepted`.
   When accepted, update `CLAUDE.md` rules in the same PR.
