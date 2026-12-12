> **Scope:** Operational practices for keeping `.github/workflows/` maintainable on ArchLucid trunk. Internal engineering only.

# GitHub Actions hygiene

Operational practices for keeping `.github/workflows/` maintainable on ArchLucid trunk.

## Trunk vs release candidates

| Concern | Where it lives |
| --- | --- |
| PR + merge queue gates | `ci.yml` only. Other workflows are `workflow_dispatch`, `schedule`, or the trunk push corset |
| FND-167 / FND-195 / FND-199 / FND-236–240 proofs on PRs | Path lanes in `ci.yml` (from `detect_ci_path_lanes.py`); matching `workflow_dispatch` workflows kept for manual reruns |
| Push corset | `ui-typecheck-on-push.yml` on `master` / `main` only |
| Full regression matrix | `ci.yml` **`workflow_dispatch`** on `master`, `main`, or `RC<n>` |
| OpenAPI snapshot regen | `openapi-snapshot-refresh.yml` dispatch on trunk or `RC*` |
| Release blocking guards | `rc-release-gate.yml` on `release/**`, `v*-rc*` tags |
| Private-beta JwtBearer smoke | `ci.yml` job `ui-e2e-live-beta-access` (manual full CI) |

Numbered **`RC*`** branches are not pull-request targets. Retired RC regression workflow packs should be deleted when the cut ships; do not reintroduce push-triggered full CI on RC branches.

## Executable guards (beta-readiness wiring)

`scripts/ci/run_beta_readiness_wiring_guards.sh` includes:

| Script | Purpose |
| --- | --- |
| `check_workflow_pull_request_branches.py` | Only `ci.yml` may use `pull_request` / `merge_group`, and those branches must be `main`/`master` (no `architecture/`, `audit/`, `integration/`, or `RC<n>`). `push` is limited to `ui-typecheck-on-push.yml`, `publish-cli.yml`, `rc-release-gate.yml`, and `codeql.yml` |
| `check_github_actions_run_block_scalars.py` | Multiline `run:` must use block scalars |
| `check_live_api_private_beta_access_ci_wiring.py` | Private-beta job wired in `ci.yml` |

## Full CI dispatch kill-switch

Set repository variable **`ARCHLUCID_CI_FULL_DISPATCH_DISABLED`** to **`true`** to reject new `ci.yml` `workflow_dispatch` runs at `validate-full-ci-dispatch` (emergency runner conservation). Clear the variable to re-enable.

## Schema / FND verification

Prefer **`fnd015-consolidated-reference-verification.yml`** for `schemas/**` changes. Do not add narrow duplicate workflows for individual FND test modules unless a deliberate, documented exception is required.

## Golden cohort + private-beta optional check

`golden-cohort-gate-required-check.json` lists five trunk checks. **`golden-cohort-gate-private-beta-addon.json`** adds `Operator UI: private-beta access-path (JwtBearer)` as a sixth required check — apply only after an owner-witnessed green manual full CI on `master`, via `scripts/ci/apply-golden-cohort-gate-ruleset.ps1`.

## Integration workflow examples

Manifest-delta composite actions are documented under `docs/integrations/GITHUB_ACTION_*.md` with copy-paste `workflow_dispatch` YAML. The monorepo does not register example workflows under `.github/workflows/`.

## Periodic owner tasks

1. **Stale remote branches** — delete merged `architecture/*`, `integration/*`, and retired `RC*` branches when no open PRs reference them (`scripts/ci/list_stale_openapi_snapshot_branches.sh` is the pattern for OpenAPI refresh branches).
2. **Workflow action pins** — prefer SHA-pinned `uses:` for third-party actions; align with `FORCE_JAVASCRIPT_ACTIONS_TO_NODE24` in heavy workflows.
3. **Scheduled overlap** — treat ZAP/k6/Schemathesis/Stryker scheduled workflows as report-only unless explicitly promoted to merge-blocking (see `evergreen-agent.yml` and `scripts/ci/evergreen/workflow_router.py`).
4. **Trunk matrix measurement** — weekly `trunk-matrix-measurement.yml` records corset vs full-matrix gap in `docs/library/TRUNK_CI_MEASUREMENT.md`.

## Removing workflows

Before deleting a workflow file, search for references in `scripts/ci/`, `test_evergreen_workflow_router.py`, and `docs/`. Update guards and runbooks in the same change.