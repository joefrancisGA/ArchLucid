# Overnight E2E + cognitive-load work queue

**Purpose:** Serialized backlog for Cloud Agents, path-scoped Playwright, and `check_securenow_cognitive_load.py`. Not full `ci.yml`. Owner walks (M-311, M-315, etc.) stay out of scope.

**Rules**

- One row → one branch `cursor/<slug>-577a` → one PR to `master`.
- Verification: path-scoped jobs only (`ui-playwright-infra-diagrams-layout`, vitest, scoped `dotnet test`, cognitive-load Python script).
- Skipped SQL or skipped Playwright is not done.
- After push: subscribe this run to `subscribe_github_ci` for the head branch.

## Active (in flight)

_None — dequeue next queued row after rebasing stale PR heads onto current `master`._

## Completed (merged / trunk)

| # | ID | PR / note |
| --- | --- | --- |
| 1–24 | Overnight EL / E2E / COG slices | #9828–#9959, #9962 |
| 25 | SN-LIFT-05 | #9964 |
| 26 | SN-LIFT-06 | **Trunk** |
| 27 | SN-LIFT-13 | #10053 |
| 28–20 | SN-LIFT-14–20 | **Trunk** |
| 33 | EL-3j | #10055 — multi-subscription negative authorization |
| 34 | FND-stack | #10045–#10054 (**merged** via stack async merge) |
| — | SN-LIFT-01–12 | **Trunk** |
| 3a–3j | EL SQL replay | **Trunk** |

## Queued (dequeue in order)

| # | ID | Prompt / source | Branch slug | Notes |
| --- | --- | --- | --- | --- |
| 32 | EL-coordinator | `EVIDENCE_LAB_FULL_SQL_COORDINATOR.md` | `evidence-lab-sql-coordinator-577a` | Owner authorization — not a timer-sized slice |
| 35 | FND-closeout | #10008 `cursor/fnd121-122-123-closeout-3bdc` | — | Rebase + CI; **DIRTY** vs current master |
| 36 | Aspects | #10046 / #10051 governance batches | — | Rebase + CI |

## Dequeue prompt (paste to Cloud Agent / timer)

See `scripts/agent/overnight-dequeue-prompt.txt`.

## Local commands (reference)

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Persistence.Tests/ArchLucid.Persistence.Tests.csproj \
  --filter 'FullyQualifiedName~SecureNowSqlOfflineQuestionReplayTests'

python3 scripts/ci/check_securenow_cognitive_load.py
```