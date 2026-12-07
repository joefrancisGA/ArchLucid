# Overnight E2E + cognitive-load work queue

**Purpose:** Serialized backlog for Cloud Agents, path-scoped Playwright, and `check_securenow_cognitive_load.py`. Not full `ci.yml`. Owner walks (M-311, M-315, etc.) stay out of scope.

**Rules**

- One row → one branch `cursor/<slug>-577a` → one PR to `master`.
- Verification: path-scoped jobs only (`ui-playwright-infra-diagrams-layout`, vitest, scoped `dotnet test`, cognitive-load Python script).
- Skipped SQL or skipped Playwright is not done.
- After push: subscribe this run to `subscribe_github_ci` for the head branch.

## Active (in flight)

_None — refill queued rows after owner triage._

## Completed (merged / trunk)

| # | ID | PR / note |
| --- | --- | --- |
| 36 | Aspects-0022/0023 | #10046, #10051 — governance batch regressions + ledger |
| 37 | EL-3k | #10058 |
| 35 | FND-closeout-doc | #10060 |
| 32–34, 25–27, 1–24 | Prior slices | See prior merges |
| 3a–3k | EL SQL replay | **Trunk** |

## Queued (dequeue in order)

| # | ID | Prompt / source | Branch slug | Notes |
| --- | --- | --- | --- | --- |
| 38 | Housekeeping | Close **#10008** without merge | — | Superseded by #10060 |
| 39 | EL-CLI | `EVIDENCE_LAB_SQL_QUESTION_REPLAY.md` disposable SQL catalog CLI | `evidence-lab-sql-cli-577a` | Owner-sized; needs authorization |
| 40 | Aspects-next | `TEST-ASPECTS-0024+` systematic review | — | **Parked** until next batch is scheduled |

## Dequeue prompt (paste to Cloud Agent / timer)

See `scripts/agent/overnight-dequeue-prompt.txt`.

## Local commands (reference)

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Api.Tests/ArchLucid.Api.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~CreateGovernancePromotionRequestValidatorTests|FullyQualifiedName~GovernanceControllerDryRunTests'
```