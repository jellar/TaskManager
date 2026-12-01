#!/usr/bin/env bash
# PreToolUse hook: blocks agent edits to protected paths.
# Exit code 2 blocks the tool call and shows stderr to Claude.
# Override for a specific story by setting ALLOW_PROTECTED_EDITS=1 in the session (human decision).
set -euo pipefail
input="$(cat)"
file_path="$(printf '%s' "$input" | sed -n 's/.*"file_path"[[:space:]]*:[[:space:]]*"\([^"]*\)".*/\1/p' | head -n1)"
[ -z "$file_path" ] && exit 0
[ "${ALLOW_PROTECTED_EDITS:-0}" = "1" ] && exit 0

case "$file_path" in
  *.env|*.env.*|*/secrets/*|*.pfx|*.pem|*.key)
    echo "Blocked: $file_path may hold secrets. Use Key Vault / user-secrets instead." >&2; exit 2 ;;
  */.github/workflows/*)
    echo "Blocked: CI workflows are human-owned. Propose the change in the PR description instead." >&2; exit 2 ;;
  */infra/parameters/prod*|*/infra/*.prod.*)
    echo "Blocked: production infrastructure parameters need a human edit." >&2; exit 2 ;;
  */docs/architecture/adr/*)
    if printf '%s' "$input" | grep -q 'Status: Accepted'; then
      echo "Blocked: only the human may mark an ADR Accepted." >&2; exit 2
    fi ;;
esac
exit 0
