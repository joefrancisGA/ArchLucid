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
| 38 | Housekeeping | See timer PR — `FND_PR_10008_SUPERSEDED.md`; **close #10008 in GitHub UI** |
| 36 | Aspects-0022/0023 | #10046, #10051 |
| 37 | EL-3k | #10058 |
| 35 | FND-closeout-doc | #10060 |
| 3a–3k | EL SQL replay | **Trunk** |

## Queued (dequeue in order)

| # | ID | Prompt / source | Branch slug | Notes |
| --- | --- | --- | --- | --- |
| 41 | EL-3l | `EVIDENCE_LAB_SQL_QUESTION_REPLAY.md` multi-subscription dismiss counts | `evidence-lab-sql-multi-sub-dismiss-counts-577a` | Timer-sized SQL replay slice |
| 39 | EL-CLI | Disposable SQL catalog CLI | `evidence-lab-sql-cli-577a` | **Owner authorization** required |
| 40 | Aspects-next | `TEST-ASPECTS-0024+` | — | **Parked** |

## Dequeue prompt (paste to Cloud Agent / timer)

See `scripts/agent/overnight-dequeue-prompt.txt`.