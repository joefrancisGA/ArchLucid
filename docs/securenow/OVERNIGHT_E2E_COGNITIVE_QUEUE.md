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
<<<<<<< HEAD
| 43 | EL-6b | `cursor/evidence-lab-full-coordinator-foreign-577a` | Full coordinator routing foreign-scope ratchet |
=======
| — | — | — | *None on `master`; see Open PR below.* |
>>>>>>> origin/master

## Completed (merged / trunk)

| # | ID | PR / note |
| --- | --- | --- |
| 41 | EL-3l | #10075 |
| 38 | Housekeeping | #10067 + `FND_PR_10008_SUPERSEDED.md` |
| 36–37, 35, 3a–3k | Prior slices | See prior merges |

## Open PR (awaiting CI / merge)

| # | ID | PR | Branch |
| --- | --- | --- | --- |
| 42 | EL-3m | #10078 | `cursor/evidence-lab-sql-multi-sub-dismiss-authz-577a` |
<<<<<<< HEAD
=======
| 43 | EL-6b | #10095 | `cursor/evidence-lab-full-coordinator-foreign-577a` |
>>>>>>> origin/master

## Queued (dequeue in order)

| # | ID | Prompt / source | Branch slug | Notes |
| --- | --- | --- | --- | --- |
| 43 | EL-6b | `docs/securenow/EVIDENCE_LAB_FULL_SQL_COORDINATOR.md` | `evidence-lab-full-coordinator-foreign-577a` | Foreign-scope negative on full coordinator replay |
| 39 | EL-CLI | Disposable SQL catalog CLI | `evidence-lab-sql-cli-577a` | **Owner authorization** required |
| 40 | Aspects-next | `TEST-ASPECTS-0024+` | — | **Parked** |
| 44 | EL-6c | `EVIDENCE_LAB_FULL_SQL_COORDINATOR.md` | `evidence-lab-coordinator-search-coverage-577a` | Foreign-scope search-coverage ratchet (after **#43**) |

## Dequeue prompt (paste to Cloud Agent / timer)

See `scripts/agent/overnight-dequeue-prompt.txt`.