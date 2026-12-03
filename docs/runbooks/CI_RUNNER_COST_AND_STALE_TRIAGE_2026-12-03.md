# CI runner cost and stale queue triage — 2026-12-03

## Runner utilization

The [413-run report artifact](https://github.com/joefrancisGA/ArchLucid/actions/runs/47127851420/artifacts/15739143851)
covers runs created December 3 from 7:00 through 8:59 a.m. ET.

**Retention note:** GitHub Actions artifacts are subject to retention policies and may be deleted/expire, which can break the link above over time. Treat the artifact as a convenience copy, not the sole long-lived evidence source. (If no workflow-specific retention is configured, the repository/org default retention applies; expect the link may stop working after the configured retention window.)

**How to regenerate if the artifact is missing:**
1. Recreate the run set for the same window (Dec 3, 07:00–08:59 ET) by listing workflow runs via the GitHub API and filtering by `created_at` (convert ET to UTC when filtering).
   - Example (using `gh` CLI; adjust dates to the exact UTC window you intend):
     - `gh api -H "Accept: application/vnd.github+json" repos/joefrancisGA/ArchLucid/actions/runs --paginate -q '.workflow_runs[] | {id, name, event, created_at}'`
2. For each run ID, fetch jobs and sum durations by runner label:
   - `gh api -H "Accept: application/vnd.github+json" repos/joefrancisGA/ArchLucid/actions/runs/{run_id}/jobs --paginate`
3. Compute `elapsed_minutes` as the difference between each job’s `started_at` and `completed_at` (exclude jobs without `completed_at`), then:
   - Sum across runner labels per run.
   - Join run IDs to workflow name (`name`) and event (`event`), then aggregate totals as shown below.

Join the regenerated run IDs to the workflow and event returned by GitHub Actions, then sum `elapsed_minutes` across runner labels per run. All 413 IDs joined. The captured total is **723.58 runner minutes**. This is elapsed runner use, not billing, queue time, a count of completed runs, or the final cost of still-running work. Unfinished jobs are excluded from duration.

| Rank | Repeated workflow / event | Runs | Runner minutes |
| ---: | --- | ---: | ---: |
| 1 | FND-011 HTTP and OpenAPI Verification / PR | 10 | 93.38 |
| 2 | Copilot Code Review / dynamic | 14 | 85.13 |
| 3 | FND-061 Evidence Authorization / PR | 15 | 79.12 |
| 4 | FND-011 .NET Projection Tests / PR | 9 | 60.43 |
| 5 | UI typecheck on push / push | 16 | 43.92 |

| Rank | Run | Workflow | Runner minutes |
| ---: | --- | --- | ---: |
| 1 | [47118493081](https://github.com/joefrancisGA/ArchLucid/actions/runs/47118493081) | CI / PR | 32.18 |
| 2 | [47117666778](https://github.com/joefrancisGA/ArchLucid/actions/runs/47117666778) | UI typecheck on push | 22.62 |
| 3 | [47118696530](https://github.com/joefrancisGA/ArchLucid/actions/runs/47118696530) | UI typecheck on push | 21.30 |
| 4 | [47121296776](https://github.com/joefrancisGA/ArchLucid/actions/runs/47121296776) | Copilot Code Review | 18.72 |
| 5 | [47121245223](https://github.com/joefrancisGA/ArchLucid/actions/runs/47121245223) | Copilot Code Review | 17.93 |
| 6 | [47121196827](https://github.com/joefrancisGA/ArchLucid/actions/runs/47121196827) | Copilot Code Review | 17.78 |
| 7 | [47119788753](https://github.com/joefrancisGA/ArchLucid/actions/runs/47119788753) | Private-beta access on push | 14.37 |
| 8 | [47117667501](https://github.com/joefrancisGA/ArchLucid/actions/runs/47117667501) | Private-beta access on push | 14.15 |
| 9 | [47119250540](https://github.com/joefrancisGA/ArchLucid/actions/runs/47119250540) | FND-011 HTTP and OpenAPI Verification | 12.93 |
| 10 | [47121226790](https://github.com/joefrancisGA/ArchLucid/actions/runs/47121226790) | FND-011 HTTP and OpenAPI Verification | 12.72 |

**Decision.** Do not skip the entire FND-011 job. FND-061 overlaps with some
test classes but does not replace the SQL-backed two-tenant HTTP evidence.
The FND-011 snapshot reused the HTTP job's existing build and accounted for
197 seconds across eight successful runs in the sample. Two standalone push
snapshot jobs took another 500 seconds combined
([254 seconds](https://github.com/joefrancisGA/ArchLucid/actions/runs/47117666778/job/144294281015)
and [246 seconds](https://github.com/joefrancisGA/ArchLucid/actions/runs/47118696530/job/144301710490)).
These are observed pre-change job durations, not measured savings. [PR #9121](https://github.com/joefrancisGA/ArchLucid/pull/9121)
makes formal snapshot verification manual-only while preserving HTTP and SQL
checks. At review time, the protected branch checked was `main`, and its effective
branch protection showed **no required status check contexts** (GitHub UI: **Settings → Branches → Branch protection rules → `main` → “Require status checks to pass before merging”**; API equivalent: `GET /repos/joefrancisGA/ArchLucid/branches/main/protection` and confirm `required_status_checks.contexts` is empty / not enabled). No branch settings were changed and no actual savings
are claimed until a comparable post-change window exists. Snapshot regeneration
remains a separate operation.

## Oldest entries on the queued obsolete shortlist

The original shortlist was taken at 11:36–11:37 a.m. ET. The recheck uses the
Actions run and its jobs plus the associated PR's full head SHA and merged state.
All five runs were still queued and matched already-merged PR heads. These
entries have no outstanding PR decision. Queued jobs without an assigned runner
show where work waited, but do not prove a runner outage or the scheduler's root
cause. Do not cancel or rerun on age alone.

| Created (ET) | Run / PR | Latest observed remaining work | Disposition |
| --- | --- | --- | --- |
| 8:44:49 a.m. | [47118942586](https://github.com/joefrancisGA/ArchLucid/actions/runs/47118942586) / [#9026](https://github.com/joefrancisGA/ArchLucid/pull/9026) | One queued CI summary job, no runner assigned | Obsolete candidate, no active PR dependency |
| 8:45:09 a.m. | [47119001544](https://github.com/joefrancisGA/ArchLucid/actions/runs/47119001544) / [#9025](https://github.com/joefrancisGA/ArchLucid/pull/9025) | One queued CI summary job, no runner assigned | Obsolete candidate, no active PR dependency |
| 8:45:52 a.m. | [47119138070](https://github.com/joefrancisGA/ArchLucid/actions/runs/47119138070) / [#9027](https://github.com/joefrancisGA/ArchLucid/pull/9027) | One queued CI summary job, no runner assigned | Obsolete candidate, no active PR dependency |
| 8:46:30 a.m. | [47119250043](https://github.com/joefrancisGA/ArchLucid/actions/runs/47119250043) / [#9023](https://github.com/joefrancisGA/ArchLucid/pull/9023) | Ten queued Terraform matrix entries, no runner assigned | Obsolete candidate, no active PR dependency |
| 8:48:29 a.m. | [47119605114](https://github.com/joefrancisGA/ArchLucid/actions/runs/47119605114) / [#9028](https://github.com/joefrancisGA/ArchLucid/pull/9028) | Eight queued Terraform matrix entries, no runner assigned | Obsolete candidate, no active PR dependency |

Retain the links as operations evidence. Leave the runs unchanged. If a later
cleanup is authorized, recheck latest attempt and release dependencies first.
