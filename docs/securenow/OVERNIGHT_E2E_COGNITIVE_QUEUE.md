# Overnight E2E + cognitive-load work queue

**Purpose:** Serialized backlog for Cloud Agents, path-scoped Playwright, and `check_securenow_cognitive_load.py`. Not full `ci.yml`. Owner walks (M-311, M-315, etc.) stay out of scope.

**Rules**

- One row → one branch `cursor/<slug>-577a` → one PR to `master`.
- Verification: path-scoped jobs only (`ui-playwright-infra-diagrams-layout`, vitest, scoped `dotnet test`, cognitive-load Python script).
- Skipped SQL or skipped Playwright is not done.
- After push: subscribe this run to `subscribe_github_ci` for the head branch.

## Active (in flight)

_None._

## Completed (merged / trunk)

| # | ID | PR / note |
| --- | --- | --- |
| 37 | EL-3k | #10058 — multi-subscription answer question counts |
| 35 | FND-closeout-doc | #10060 — doc closeout; stale #10008 should be closed without merge |
| 32–34, 25–27, 1–24 | Prior slices | See prior rows |
| 3a–3k | EL SQL replay | **Trunk** |

## Queued (dequeue in order)

| # | ID | Prompt / source | Branch slug | Notes |
| --- | --- | --- | --- | --- |
| 36 | Aspects | #10046 / #10051 | — | Rebase onto `master` + path-scoped CI |

## Dequeue prompt (paste to Cloud Agent / timer)

See `scripts/agent/overnight-dequeue-prompt.txt`.