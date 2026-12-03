# GitHub from skills and agents: REST recipes

Skills and agents talk to GitHub **only through the REST API** (`gh api …`). The `gh pr`, `gh issue`
and `gh repo` subcommands use GraphQL, which Claude Code cloud sessions block (HTTP 403). REST works
everywhere: locally, in cloud sessions and in GitHub Actions.

## Setup (once per command block)

```bash
REPO=$(git remote get-url origin | sed -E 's#^(git@|https://)github\.com[:/]##; s#\.git$##')   # e.g. jellar/taskmanager
```

- Do not use `gh repo view` or rely on `{owner}/{repo}` placeholders; use `$REPO`.
- **Reads** always pass `--method GET` (then `-f` flags become query parameters). The permission
  allow-list in `.claude/settings.json` matches that prefix, so reads run without prompts; writes ask.
- If `gh` reports an invalid `GH_TOKEN` (cloud sessions inject credentials through a proxy), prefix the
  command with `env -u GH_TOKEN`.
- Use `--paginate` for lists that can exceed 100 items, `--jq` to shape output.

## Pull requests

```bash
# Open a PR (body from a file written from .github/pull_request_template.md)
gh api "repos/$REPO/pulls" -f title='[S-01-03] Angular workspace and app shell' \
  -f head="$(git branch --show-current)" -f base=main -F body=@pr-body.md --jq .html_url
# Draft PR: add  -F draft=true

# View, diff, files
gh api --method GET "repos/$REPO/pulls/123" --jq '{state, merged: .merged_at, head: .head.ref, title}'
gh api --method GET "repos/$REPO/pulls/123" -H "Accept: application/vnd.github.diff"
gh api --method GET "repos/$REPO/pulls/123/files" --paginate --jq '.[].filename'

# Update title/body
gh api --method PATCH "repos/$REPO/pulls/123" -F body=@pr-body.md

# List merged PRs (newest first) and filter by title prefix
gh api --method GET "repos/$REPO/pulls" -f state=closed -f sort=updated -f direction=desc -f per_page=100 --paginate \
  --jq '.[] | select(.merged_at != null and (.title | test("^\\[(S-01-|PRD-01)"))) | "\(.number)\t\(.merged_at)\t\(.title)"'

# CI status of the PR head
SHA=$(gh api --method GET "repos/$REPO/pulls/123" --jq .head.sha)
gh api --method GET "repos/$REPO/commits/$SHA/check-runs" --jq '.check_runs[] | "\(.name)=\(.conclusion // .status)"'

# Review comments (inline), reviews, and conversation comments
gh api --method GET "repos/$REPO/pulls/123/comments" --paginate --jq '.[] | "\(.path):\(.line) \(.user.login): \(.body)"'
gh api --method GET "repos/$REPO/pulls/123/reviews" --jq '.[] | "\(.state) \(.user.login)"'
gh api --method GET "repos/$REPO/issues/123/comments" --paginate --jq '.[].body'

# Comment on a PR or issue
gh api "repos/$REPO/issues/123/comments" -F body=@comment.md
```

Never merge a PR (`PUT …/pulls/N/merge`) — merging is a human gate. `.claude/settings.json` denies all `gh api` PUT calls.

## Issues

```bash
# List issues (PRs also appear in this endpoint — filter them out)
gh api --method GET "repos/$REPO/issues" -f state=all -f labels=prd:PRD-01 -f per_page=100 --paginate \
  --jq '.[] | select(.pull_request == null) | "\(.number)\t\(.title)"'

# Find an issue by title text (search index can lag a few seconds after creation)
gh api --method GET search/issues -f q="repo:$REPO is:issue in:title S-01-03" --jq '.items[].number'

# Create (JSON input keeps labels as an array)
jq -n --arg t '[S-01-03] Angular workspace and app shell' --rawfile b body.md \
  '{title:$t, body:$b, labels:["prd:PRD-01","type:story","status:ready","size:3"], milestone: 1}' \
  | gh api "repos/$REPO/issues" --input - --jq .number

# Update labels / state
gh api "repos/$REPO/issues/9/labels" -f 'labels[]=status:in-progress'
gh api --method DELETE "repos/$REPO/issues/9/labels/status:ready"
gh api --method PATCH "repos/$REPO/issues/9" -f state=closed
```

## Labels and milestones

```bash
gh api --method GET "repos/$REPO/labels" -f per_page=100 --paginate --jq '.[].name'
gh api "repos/$REPO/labels" -f name='prd:PRD-02' -f color=1d76db -f description='PRD-02 Tenancy, identity and access'

gh api --method GET "repos/$REPO/milestones" -f state=all -f per_page=100 --jq '.[] | "\(.number)\t\(.title)"'
gh api "repos/$REPO/milestones" -f title='PRD-02 Tenancy, identity and access' -f description='Weeks 1-2'
```

## Releases and tags

```bash
gh api --method GET "repos/$REPO/releases/latest" --jq .tag_name
gh api "repos/$REPO/releases" -f tag_name=v0.1.0 -f name='v0.1.0' -F body=@docs/releases/v0.1.0.md -F draft=true
```
