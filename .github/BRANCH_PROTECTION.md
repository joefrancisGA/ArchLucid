# Branch protection (one-time GitHub setup)

GitHub cannot enforce required checks from a file in the repo. After this workflow has produced at least one **green** run on your default branch, apply the following in the UI (or via org automation).

## Where to configure

**Repository:** Settings → Branches → Add branch protection rule (or **Rulesets** → New branch ruleset).

Target: `main` and/or `master` (match both if you use either).

## Recommended settings

- Require a pull request before merging (optional but typical).
- Require status checks to pass before merging: **enabled**.
- Require branches to be up to date before merging: optional (stricter).

### Status checks to require

Use **exact** names as they appear on a completed run (Settings shows autocomplete after one green build). Typical names for this repository:

| Check name |
|------------|
| `CI: prompt-injection regression (strict + block layer)` |
| `CI: agent offline regression (eval corpus + prompt JSON baseline)` |
| `Go-to-market: demo workspace pins (manifest vs docs + seeds)` |
| `Terraform: validate private stack (no backend)` |
| `Terraform: validate main / edge / entra (no backend) (infra/terraform)` |
| `Terraform: validate main / edge / entra (no backend) (infra/terraform-edge)` |
| `Terraform: validate main / edge / entra (no backend) (infra/terraform-entra)` |
| `IaC: hosted prod scaffold sync parity` |
| `.NET: fast core (corset)` |
| `.NET: full regression (SQL)` |
| `Operator UI: unit (Vitest)` |
| `Operator UI: e2e smoke (Playwright)` |
| `Containers: Docker build smoke` |
| `CodeQL (csharp)` — **do not require on PRs** while `.github/workflows/codeql.yml` has no `pull_request` trigger (trunk / weekly / `workflow_dispatch` only) |
| `CodeQL (javascript)` — same constraint as csharp |
| `cohort-real-llm-gate` — when **`vars.ARCHLUCID_GOLDEN_COHORT_REAL_LLM`** is **`true`**; see [`docs/runbooks/GOLDEN_COHORT_REAL_LLM_GATE.md`](docs/runbooks/GOLDEN_COHORT_REAL_LLM_GATE.md) |
| `PR: coverage comment` — optional on **full CI** (`workflow_dispatch`): posts only on same-repo **pull_request** events when wired that way; trimmed PR runs skip merged coverage so this job does not apply on PR |

**Terraform validation is build-only.** The Terraform names above identify merge-queue and RC build checks. Matrix Terraform jobs publish one check per root on those builds. Do not add those check names as ordinary PR requirements or count skipped PR jobs as validation.

Checks from **`.NET: full regression (SQL)`** through **`Containers: Docker build smoke`** (and **`PR: coverage comment`**) run only on **full CI** (`workflow_dispatch`), not on trimmed **pull_request** runs.

**GitLeaks is build-only.** Do not require its context for ordinary PRs or treat a skipped PR job as a passing scan. GitLeaks still blocks its dependent jobs on the push corset, manual CI builds and `merge_group` builds. A merge-queue ruleset may require it on the combined SHA, where the scan actually runs.

### Live ruleset (do not guess from JSON alone)

GitHub cannot apply rulesets from files in the repo. The list below is historical. As of 2026-12-02, active ruleset **`Core merge checks`** (id `21654724`) targets `master`/`main` with no required check contexts. The legacy JSON templates include GitLeaks. Do not apply them unchanged as ordinary PR gates.

- `cohort-real-llm-gate`
- `Security: gitleaks (secret scan)` — build-only now, not an ordinary PR gate
- `.NET: fast core (corset)` — PR/full CI corset job name in `ci.yml` (use this exact string in the live ruleset; do not substitute the push-only sibling below)
- `.NET: push corset (build + fast core Core/Decisioning)` — sibling job on `ui-typecheck-on-push.yml` for `master`/`main` push only
- `Operator UI: typecheck (blocking)`
- `CI: beta-readiness wiring guards`

**Not in the five-check JSON** (do not pretend the live ruleset requires them):

- `.NET: OpenAPI v1 contract snapshot (fail-fast)` — manual-dispatch only in `CI` and the push-corset workflow. Do not add this check as a required PR, merge-group or push context.
- `Operator UI: private-beta access-path (JwtBearer)` — produced by `.github/workflows/private-beta-access-on-push.yml` on trunk push. **Do not** add as a sixth golden-cohort required check until the owner applies it after a green run. After the first green private-beta smoke on `master`, apply [`.github/rulesets/golden-cohort-gate-private-beta-addon.json`](rulesets/golden-cohort-gate-private-beta-addon.json) via `.\scripts\ci\apply-golden-cohort-gate-ruleset.ps1 -PayloadPath .github/rulesets/golden-cohort-gate-private-beta-addon.json` (or merge into `golden-cohort-gate-required-check.json`) and re-run the script (or add the check in GitHub Rulesets UI).

Owner apply: `.\scripts\ci\apply-golden-cohort-gate-ruleset.ps1` after one green `ui-typecheck-on-push.yml` run that includes the beta-readiness job.

**RC35 cut (2026-10-10):** branch `RC35` at `c059d8a2e2` — master plus `origin/RC34` merge (trunk-preferred). Re-run push corset and private-beta witnesses on `RC35` before applying ruleset changes.

**RC34 witness (2026-10-07):** completed run `37642959507` on SHA `5396261f3d` produced green gitleaks, typecheck, OpenAPI, beta-readiness, and push-corset jobs; private-beta JwtBearer run `37642959086` was also green. The live ruleset still targets `master`/`main`, so the private-beta addon remains an owner decision after a green `master` JwtBearer run. **Do not** apply [`.github/rulesets/golden-cohort-gate-private-beta-addon.json`](rulesets/golden-cohort-gate-private-beta-addon.json) until that condition is met.

Dry-run (does not mutate GitHub): inspect the JSON, then run the script only as an owner with `gh` admin. Confirm that every required context actually runs on the event where the ruleset will enforce it.

### Full `ci.yml` matrix triage (QR-13)

Last completed **`workflow_dispatch`** on `master` failed on 2026-08-28 (run `33193938737`). Push corset and typecheck paths have moved since then. See [`docs/quality/ci-yml-matrix-triage-2026-09-09.md`](../docs/quality/ci-yml-matrix-triage-2026-09-09.md) for per-job pass/fail, fixes, and known-red backlog. **Do not** add required checks beyond [`golden-cohort-gate-required-check.json`](rulesets/golden-cohort-gate-required-check.json) when triaging.

### Merge queue (owner apply — closes v8 §17 item 4)

GitHub **merge queue** validates the **combined merge-result SHA** (`merge_group` workflow event) before landing on `master`/`main`. That closes the gap where two green PR branches still break when merged (path-skipped `.NET: fast core (corset)` on docs-only PRs is the exhibit).

**Agent half (in-repo):**

- `.github/workflows/ci.yml` triggers on `merge_group` and never path-skips the corset build on that event (`scripts/ci/detect_ci_path_lanes.py` reason `merge_group_semantic_conflict_guard`).
- Draft ruleset JSON: [`.github/rulesets/golden-cohort-gate-merge-queue.json`](rulesets/golden-cohort-gate-merge-queue.json) — `merge_queue` parameters plus the **same five** required contexts as [`golden-cohort-gate-required-check.json`](rulesets/golden-cohort-gate-required-check.json). **Do not invent check names.**

**Owner half (~2 minutes in GitHub UI or API):**

1. Settings → Rules → Rulesets → edit **`Golden cohort real-LLM gate`** (or create from the draft JSON).
2. Add rule type **Merge queue** with parameters from the draft JSON (`HEADGREEN` grouping recommended so only the combined head must pass).
3. Verify the configured checks actually run on `merge_group`, including GitLeaks if it is required.
4. Enable merge queue on the default branch. Confirm `.github/workflows/ci.yml` shows a green **`merge_group`** run before relying on the queue.

Optional script apply (review diff first): `.\scripts\ci\apply-golden-cohort-gate-ruleset.ps1 -PayloadPath .github/rulesets/golden-cohort-gate-merge-queue.json`

[`.github/rulesets/push-corset-codeql-required-check.json`](rulesets/push-corset-codeql-required-check.json) would also require `CodeQL (csharp)` and `CodeQL (javascript)`. **Do not apply that CodeQL-inclusive JSON** while CodeQL is off the PR hot path, or PRs will sit pending those checks forever.

### If you use Rulesets

Create a ruleset targeting your default branch, enable **Require status checks**, and add the same check names. Rulesets can target multiple branches in one place.

**PR vs full CI:** On **pull_request** (into `main`/`master`), `.github/workflows/ci.yml` runs pre-corset jobs except GitLeaks, plus a **trimmed** corset (same check name; skips CycloneDX SBOM, coverlet/ReportGenerator, and the finding-engine template test). Terraform provider prewarm and validation skip ordinary PRs. Hosted-prod scaffold parity remains advisory on PRs. The full post-corset matrix runs only on numbered RC branches via **Actions → CI → Run workflow** (`workflow_dispatch`).

## Staging CD automation: temporary hold (2026-11-02)

During CI stabilization, the automatic `workflow_run` trigger for `CD staging on merge` is paused to prevent skipped downstream runs. Owner-approved manual `workflow_dispatch` remains available subject to its existing repository variable, staging environment and deployment safeguards. The design below describes the **inactive** automatic mode to restore only after explicit approval and CI stabilization.

## Automatic staging deploy (supplements branch protection)

The workflow **CD staging on merge** (`.github/workflows/cd-staging-on-merge.yml`) runs only after the **CI** workflow completes successfully (`workflow_run` with `conclusion == success`). It further requires:

- `AUTO_DEPLOY_STAGING_MERGE` repository variable set to `true`
- The triggering CI run was a **push** or **workflow_dispatch** to `main` or `master` (not a PR-only green build)
- The CI run’s `head_repository` matches this repository (excludes fork PRs whose branch is named `main`)
- Checkout uses the same commit as CI (`workflow_run.head_sha`)

So even if branch protection were misconfigured, staging is not deployed from a failing main merge: **CI must finish green first**. There is a short delay (typically tens of seconds) after CI completes before staging starts.

Keep required status checks enabled in branch protection so merges to main are blocked when CI fails; the staging workflow adds a second, workflow-level gate.

## Why this matters

Without required checks, PR CI is informative only and GitHub can permit a merge with failing jobs. Check the exact build SHA for build-only evidence. See [Test execution model](../docs/library/TEST_EXECUTION_MODEL.md).

### Issue #5390 — security PR merge discipline

- Do **not** merge security-sensitive PRs while required checks are failing.
- Triage failing logs with `scripts/ci/classify_ci_check_failures.py` and `docs/engineering/CI_FAILURE_TRIAGE_5390.md`.
- Shared scorecard (16 dimensions, evidence-weighted): `config/engineering/shared_architecture_quality_scorecard.v1.json` — does not replace ArchLucid product category scores.
- Administrator confirmation still required to align live rulesets with `.github/rulesets/golden-cohort-gate-required-check.json`.
