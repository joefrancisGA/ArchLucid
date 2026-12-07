# Overnight E2E + cognitive-load work queue

**Purpose:** Serialized backlog for Cloud Agents, path-scoped Playwright, and `check_securenow_cognitive_load.py`. Not full `ci.yml`. Owner walks (M-311, M-315, etc.) stay out of scope.

**Rules**

- One row → one branch `cursor/<slug>-577a` → one PR to `master`.
- Verification: path-scoped jobs only (`ui-playwright-infra-diagrams-layout`, vitest, scoped `dotnet test`, cognitive-load Python script).
- Skipped SQL or skipped Playwright is not done.
- After push: subscribe this run to `subscribe_github_ci` for the head branch.

## Active (in flight)

| # | ID | Branch | Agent / owner | Acceptance |
| --- | --- | --- | --- | --- |
| 27 | SN-LIFT-13 | `cursor/sn-lift-13-diagram-question-next-577a` | Timer dequeue | PR #10053 — diagram question empty copy + cognitive ratchet |

## Completed (merged / trunk)

| # | ID | PR / note |
| --- | --- | --- |
| 1–24 | Overnight EL / E2E / COG slices | #9828–#9959, #9962 |
| 25 | SN-LIFT-05 | #9964 (**merged**) |
| 26 | SN-LIFT-06 | **Trunk** — `check_securenow_accessibility.py` + unit tests |
| 28–20 | SN-LIFT-14–20 | **Trunk** — score-lift slices verified on master (collection check link, Azure lead, duty split, etc.) |
| — | SN-LIFT-01–12 | **Trunk** |

## Queued (dequeue in order)

| # | ID | Prompt / source | Branch slug | Notes |
| --- | --- | --- | --- | --- |
| 31 | SN-LIFT-21+ | `securenow-score-lift-00-index.md` | — | **Parked** — lifts 01–20 shipped; extend index before new rows |
| 32 | EL-coordinator | `EVIDENCE_LAB_SQL_QUESTION_REPLAY.md` post-materialize coordinator | `evidence-lab-sql-coordinator-577a` | Owner-sized; do not dequeue without authorization |

_Empty for timer slices — merge **#10053** before starting another parallel branch._

## Dequeue prompt (paste to Cloud Agent / timer)

See `scripts/agent/overnight-dequeue-prompt.txt`.

## Local commands (reference)

```bash
python3 scripts/ci/check_securenow_cognitive_load.py
python3 -m unittest scripts.ci.test_check_securenow_cognitive_load
python3 scripts/ci/check_securenow_accessibility.py

cd archlucid-ui
npx vitest run src/lib/product-line/securenow-question-queue-empty-copy.test.ts
npx vitest run src/components/infra-evidence/SecureNowQuestionQueue.test.tsx -t "names the next action when the snapshot has no diagram questions"
```