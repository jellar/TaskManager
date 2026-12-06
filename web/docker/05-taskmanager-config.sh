#!/bin/sh
# Runs before nginx starts (nginx image entrypoint, S-01-09). Validates the stamp settings, writes the SPA's
# /config.json, and leaves API_BASE_URL for the CSP template. Any failure stops the container from starting.
set -eu

CONFIG_PATH="${CONFIG_PATH:-/usr/share/nginx/html/config.json}"

fail() {
    echo "taskmanager-config: $1" >&2
    exit 1
}

# grep matches line by line, so a value with a newline could pass on its first line: refuse control characters first.
matches() {
    case "$1" in
        *[[:cntrl:]]*) return 1 ;;
    esac
    printf '%s' "$1" | grep -Eq "$2"
}

[ -n "${API_BASE_URL:-}" ] || fail "API_BASE_URL is required"
[ -n "${TM_REGION:-}" ] || fail "TM_REGION is required"
[ -n "${TM_ENVIRONMENT:-}" ] || fail "TM_ENVIRONMENT is required"

# Same rule as the SPA (app-config.ts): an https origin, or http://localhost for local runs. No path, no quotes.
matches "$API_BASE_URL" '^(https://[A-Za-z0-9.-]+|http://localhost)(:[0-9]{1,5})?$' \
    || fail "API_BASE_URL must be an https origin (or http://localhost) without a path"
matches "$TM_REGION" '^[a-z0-9-]{1,32}$' || fail "TM_REGION must be 1-32 lowercase letters, digits or hyphens"
matches "$TM_ENVIRONMENT" '^[a-z0-9-]{1,32}$' || fail "TM_ENVIRONMENT must be 1-32 lowercase letters, digits or hyphens"

printf '{"apiBaseUrl":"%s","region":"%s","environment":"%s"}\n' "$API_BASE_URL" "$TM_REGION" "$TM_ENVIRONMENT" > "$CONFIG_PATH"
echo "taskmanager-config: wrote $CONFIG_PATH for $TM_ENVIRONMENT/$TM_REGION"
