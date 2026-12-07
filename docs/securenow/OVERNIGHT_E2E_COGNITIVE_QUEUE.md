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
| 37 | EL-3k | `cursor/evidence-lab-sql-multi-sub-counts-577a` | Timer dequeue | `EVIDENCE_LAB_SQL_QUESTION_REPLAY.md` increment 3k |

## Completed (merged / trunk)

| # | ID | PR / note |
| --- | --- | --- |
| 1–24 | Overnight EL / E2E / COG slices | #9828–#9959, #9962 |
| 25–27 | SN-LIFT-05 / 06 / 13 | #9964, trunk, #10053 |
| 28–20 | SN-LIFT-14–20 | **Trunk** |
| 32 | EL-coordinator | **Trunk** — `SecureNowFullCoordinatorSqlReplayTests` |
| 33 | EL-3j | #10055 |
| 34 | FND-stack | #10045–#10054 |
| 3a–3j | EL SQL replay | **Trunk** |

## Queued (dequeue in order)

| # | ID | Prompt / source | Branch slug | Notes |
| --- | --- | --- | --- | --- |
| 35 | FND-closeout | Retire stale #10008; doc-only backlog closeout on current `master` | `fnd-121-122-123-closeout-doc-577a` | Old branch deletes trunk assurance artifacts |
| 36 | Aspects | #10046 / #10051 | — | Rebase + path-scoped CI |

## Dequeue prompt (paste to Cloud Agent / timer)

See `scripts/agent/overnight-dequeue-prompt.txt`.

## Local commands (reference)

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Persistence.Tests/ArchLucid.Persistence.Tests.csproj \
  --filter 'FullyQualifiedName~Sql_multi_subscription_pack_answer_matches_before_and_after_question_counts'
```