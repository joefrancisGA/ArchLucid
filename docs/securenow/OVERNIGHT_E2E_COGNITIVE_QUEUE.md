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
| 33 | EL-3j | `cursor/evidence-lab-sql-multi-sub-authz-577a` | merge-everything dequeue | `EVIDENCE_LAB_SQL_QUESTION_REPLAY.md` increment 3j |

## Completed (merged / trunk)

| # | ID | PR / note |
| --- | --- | --- |
| 1–24 | Overnight EL / E2E / COG slices | #9828–#9959, #9962 |
| 25 | SN-LIFT-05 | #9964 (**merged**) |
| 26 | SN-LIFT-06 | **Trunk** — `check_securenow_accessibility.py` + unit tests |
| 27 | SN-LIFT-13 | #10053 (**merged**) |
| 28–20 | SN-LIFT-14–20 | **Trunk** |
| — | SN-LIFT-01–12 | **Trunk** |
| 3a–3i | EL SQL replay | **Trunk** — through identical-package replay |

## Queued (dequeue in order)

| # | ID | Prompt / source | Branch slug | Notes |
| --- | --- | --- | --- | --- |
| 32 | EL-coordinator | `EVIDENCE_LAB_FULL_SQL_COORDINATOR.md` | `evidence-lab-sql-coordinator-577a` | Full post-materialize coordinator — owner authorization |
| 34 | FND-stack | `fnd-assurance-batch18`–`22` | stacked PRs | Merge bottom-up via GitHub stack merge (CI **UNSTABLE** on #10045) |

## Dequeue prompt (paste to Cloud Agent / timer)

See `scripts/agent/overnight-dequeue-prompt.txt`.

## Local commands (reference)

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Persistence.Tests/ArchLucid.Persistence.Tests.csproj \
  --filter 'FullyQualifiedName~Sql_multi_subscription_pack_answer'

python3 scripts/ci/check_securenow_cognitive_load.py
```