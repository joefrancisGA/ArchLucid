> **Scope:** Serialized Cloud Agent queue for SecureNow path-scoped E2E and cognitive-load work; not full `ci.yml`, owner walk cohorts, or dequeue of parked rows without explicit unpark.

# Overnight E2E + cognitive-load work queue

**Purpose:** Serialized backlog for Cloud Agents, path-scoped Playwright, and `check_securenow_cognitive_load.py`. Not full `ci.yml`. Owner walks (M-311, M-315, etc.) stay out of scope.

**Rules**

- One row → one branch `cursor/<slug>-577a` → one PR to `master`.
- Verification: path-scoped jobs only (`ui-playwright-infra-diagrams-layout`, vitest, scoped `dotnet test`, cognitive-load Python script).
- Skipped SQL or skipped Playwright is not done.
- After push: subscribe this run to `subscribe_github_ci` for the head branch.

## Active (in flight)

| # | ID | Branch | Notes |
| --- | --- | --- | --- |
| 39 | EL-CLI | `cursor/evidence-lab-sql-cli-577a` | Disposable SQL catalog CLI (PR **#10098**) |

## Completed (merged / trunk)

| # | ID | PR / note |
| --- | --- | --- |
| 44 | EL-6c | #10106 |
| 43 | EL-6b | #10095 |
| 42 | EL-3m | #10078 |
| 45 | Queue-sync | #10096 |
| 41 | EL-3l | #10075 |
| 38 | Housekeeping | #10067 + `FND_PR_10008_SUPERSEDED.md` |
| 36–37, 35, 3a–3k | Prior slices | See prior merges |

## Open PR (awaiting CI / merge)

| # | ID | PR | Branch |
| --- | --- | --- | --- |
| 39 | EL-CLI | #10098 | `cursor/evidence-lab-sql-cli-577a` |

## Queued (dequeue in order)

| # | ID | Prompt / source | Branch slug | Notes |
| --- | --- | --- | --- | --- |
| 40 | Aspects-next | `TEST-ASPECTS-0024+` | — | Owner unparked 2026-12-08; dequeue after #39 merges |

## Dequeue prompt (paste to Cloud Agent / timer)

See `scripts/agent/overnight-dequeue-prompt.txt`.