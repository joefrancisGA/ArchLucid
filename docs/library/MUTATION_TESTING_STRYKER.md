> **Scope:** Contributor-reference — Mutation testing (Stryker.NET) — scaffolding - full detail, tables, and links in the sections below.

> **Spine doc:** [`START_HERE.md`](../START_HERE.md).


# Mutation testing (Stryker.NET) — scaffolding

## Why

**Unit tests** prove code runs; **mutation tests** ask whether assertions would fail if the implementation changed slightly. Stryker.NET mutates compiled code and re-runs tests to highlight weak or missing assertions.

## Prerequisites

- [.NET SDK](https://dotnet.microsoft.com/download) matching the repo `global.json`.
- **Local tool (repo root):** `.config/dotnet-tools.json` pins **`dotnet-stryker`**. Run `dotnet tool restore` once per clone, then `dotnet dotnet-stryker`.

## Configuration

The repo includes **`stryker-config.persistence.json`** (and the equivalent root **`stryker-config.json`**) for **Persistence** (scheduled CI label **Persistence**; thresholds **high 70 / low 55 / break 55**), plus:

- **`stryker-config.application.json`** — `ArchLucid.Application` + `ArchLucid.Application.Tests`
- **`stryker-config.agentruntime.json`** — `ArchLucid.AgentRuntime` + `ArchLucid.AgentRuntime.Tests`
- **`stryker-config.decisioning.json`** — `ArchLucid.Decisioning` + `ArchLucid.Decisioning.Tests`
- **`stryker-config.persistence-coordination.json`** — mutates `ArchLucid.Persistence/Coordination/**` (excluding `Dapper*`; SQL I/O stays covered by **Persistence** / integration tests) + all non-integration `ArchLucid.Persistence.Tests` (scheduled workflow label **PersistenceCoordination**)
- **`stryker-config.api.json`** — `ArchLucid.Api` + `ArchLucid.Api.Tests` (scheduled workflow label **Api**, added 2026-04-20). HTTP wiring code is mutation-rich, so this config starts at an honest **`thresholds.break = 55`** floor and a baseline of **55.0**, not the **70** used by the older configs. The intent is to ratchet upward on every `refresh_stryker_baselines.py` run that follows a coverage uplift PR — see § "API target (advisory ratchet)" below.
- **`stryker-config.decisioning-merge.json`** — mutates only **`ArchLucid.Decisioning/Merge/**/*.cs`** (label **DecisioningMerge**). Baseline **55.0** / **break 55** until CI establishes a measured ratchet (seven-improvements 2026-04-21).
- **`stryker-config.application-governance.json`** — mutates only **`ArchLucid.Application/Governance/**/*.cs`** (label **ApplicationGovernance**). Same baseline policy as **DecisioningMerge**.
- **`stryker-config.application-commit-critical-paths.json`** — mutates **`Governance/**/*.cs`**, **`AuthorityDrivenArchitectureRunCommitOrchestrator.cs`**, and **`ManifestFinalizationService.cs`** with a narrow **`test-case-filter`** (label **ApplicationCommitCriticalPaths**). Measured starting baseline **22.5** / **`thresholds.break` 22** (large mutate surface vs filtered tests); narrative: **[`docs/testing/MUTATION_TESTING_CRITICAL_PATHS.md`](../testing/MUTATION_TESTING_CRITICAL_PATHS.md)**.
- **`stryker-config.application-graph-merge-properties.json`** — mutates agent topology proposal graph-merge orchestration (label **ApplicationGraphMergeProperties**). Honest **`thresholds.break` 13** floor aligned with **`stryker-baselines.json`**; per-PR differential planner maps **`ArchLucid.Application/Runs/Orchestration/AgentTopologyProposalGraphMerge*`** paths to this target.

Each config enables **`json`** alongside `progress` and `html` so CI can parse **`mutation-report.json`** (mutation-testing-elements schema).

**Latest ratchet (2026-04-17):** committed **`stryker-baselines.json`** scores for **Persistence**, **Application**, **AgentRuntime**, **Decisioning**, and **PersistenceCoordination** were raised **+3.0** percentage points (**67.0 → 70.0**) toward the **75** stretch goal, without changing **`thresholds.break`** (**70**) in the Stryker configs.

Scheduled CI runs all **ten** matrix targets (Persistence, Application, AgentRuntime, Decisioning, PersistenceCoordination, Api, DecisioningMerge, ApplicationGovernance, ApplicationCommitCriticalPaths, ApplicationGraphMergeProperties) with **`-s ArchLucid.sln`** (avoids ambiguity when multiple `.sln` files exist), uploads **`StrykerOutput`** as an artifact, then runs **`scripts/ci/assert_stryker_score_vs_baseline.py`** against committed scores in **`scripts/ci/stryker-baselines.json`** (default tolerance **0.10** percentage points below baseline → fail). This is a **regression guard** on top of each config’s **`thresholds.break`** (mostly **70**; Api / DecisioningMerge / ApplicationGovernance start at **55**; **ApplicationCommitCriticalPaths** starts at **22**; **ApplicationGraphMergeProperties** starts at **13** — see **[`docs/testing/MUTATION_TESTING_CRITICAL_PATHS.md`](../testing/MUTATION_TESTING_CRITICAL_PATHS.md)** for commit-critical narrative). Inventory parity: **`FULL_MATRIX`** in **`scripts/ci/stryker_pr_plan.py`** == scheduled workflow == baseline labels (**FND-169** closeout: [`FND169_ENGINEERING_CLOSEOUT.md`](../assurance/FND169_ENGINEERING_CLOSEOUT.md)).

**Why baselines should track observed scores:** When baseline and **`thresholds.break`** are equal (currently **70**), the assert script still enforces **baseline − 0.10** pp. Prefer **observed green scores** from **`refresh_stryker_baselines.py`** (rounded **down** to one decimal, e.g. 78.37 → **78.3**) so regressions inside the passing band are caught; ratchet **up** when measured scores justify it (e.g. **72**), never down without a product decision. See **`docs/STRYKER_RATchet_TARGET_72.md`** for a safe sequence to move baselines and **`thresholds.low` / `thresholds.break`** to **72** without breaking the scheduled workflow.

### Refreshing `stryker-baselines.json` (calibrated scores)

From the repository root (after **`dotnet tool restore`**):

```bash
python3 scripts/ci/refresh_stryker_baselines.py
```

This runs **`dotnet dotnet-stryker`** once per matrix target (uses a new temporary run directory for each target), validates the single report and its run receipt, floors each score to one decimal, and rewrites **`scripts/ci/stryker-baselines.json`** with a top-level **`_measuredDate`** (ISO date, informational only; the assert script ignores it).

- **CPU / time:** expect on the order of tens of minutes per target; run on a quiet machine or overnight.
- **Subset + merge** (re-measure one project without re-running the full matrix):  
  `python3 scripts/ci/refresh_stryker_baselines.py --only Decisioning --merge-existing`  
  (requires an existing baseline file with the other **STRYKER_TARGETS** labels.)

**Reuse one completed run:** give `--skip-stryker --run-root <directory> --only <label> --merge-existing` to the refresh tool. The directory must include its matching report and `run-evidence.json`; an old bare report is not refresh evidence. Do **not** lower baselines to silence failures without a product decision.

### Score evidence and denominator

[The pinned 4.16.0 implementation](https://github.com/stryker-mutator/stryker-net/blob/f9109e24c615a7030a3b33e5532c665c974e4ec5/src/Stryker.Core/Stryker.Core/ProjectComponents/ProjectComponent.cs) computes the official score as `(Killed + Timeout) / (Killed + Timeout + Survived + NoCoverage)`. Compile and runtime errors are invalid mutants, not detected mutants; ignored and pending mutants are excluded. The pinned JSON reporter emits a schema-2 inventory and does not emit an aggregate score. Recompute the official percentage from the inventory and reconcile it to the CLI's displayed score. Ignore nested scores for aggregate comparison; if a report adds a top-level score, it must be finite, in range, and agree with the inventory within display precision.

The shared evidence runner uses a fresh directory on a clean, pinned checkout. It binds the target, base (for differential runs), configuration digest, report digest, CLI version and created-mutant count. Missing, mismatched, or incomplete evidence cannot pass. A verified differential run with no generated mutants or with all mutants removed by the since filter is **not scored**. A full run with a zero denominator, or a differential run with unexplained zero, is not valid baseline evidence. When the pinned CLI counts mutants from files the JSON reporter replaces with empty mutate-filter entries, keep `stryker-console.log` next to the run receipt. Its digest and exact generated, skipped, scheduled, and uncovered counts must reconcile with the report. Only omitted ignored and compile-error rows can explain the difference. An unchanged displayed score cannot excuse missing scheduled or uncovered mutants.

Mutation Aspects keeps assertion kills and its coverage-inclusive rate separate from the official score. It reports survivors, uncovered mutants, timeouts, errors, ignored and incomplete states distinctly. The pinned reporter does not have an equivalent-mutant status, so the equivalent count is unknown rather than estimated from ignored mutants. Previously committed baseline values and thresholds are not reset. The corrected calculation can read lower where the previous fallback omitted uncovered mutants or counted errors as detected.

The path-scoped PR evidence check runs one tiny disposable .NET target against independently asserted behavior and compares the verified report with the real pinned CLI. It also checks the manual workflow wiring and exercises revision validation with disposable Git history (**FND-169** engineering closed — see [`FND169_ENGINEERING_CLOSEOUT.md`](../assurance/FND169_ENGINEERING_CLOSEOUT.md)). It does not dispatch the manual workflow or run the product matrix.

### FND-164 PersistenceCoordination closeout

Engineering assurance record: [`FND164_ENGINEERING_CLOSEOUT.md`](../assurance/FND164_ENGINEERING_CLOSEOUT.md) (**TG-AUD-02**, engineering closed 2026-12-10). Differential dispatch and matrix inventory → **FND-169** ([`FND169_ENGINEERING_CLOSEOUT.md`](../assurance/FND169_ENGINEERING_CLOSEOUT.md)).

[The hosted target run](https://github.com/joefrancisGA/ArchLucid/actions/runs/46317790347) on `965100ba3d30c4a6f2107147420176a181b67386` discovered 3,581 tests and completed Stryker.NET 4.16.0. [The separate non-integration baseline](https://github.com/joefrancisGA/ArchLucid/actions/runs/46314920178) executed and passed all 3,581 after the two UTC fixture corrections. The SDK probing change fixed the pinned runner's discovery abort without changing the production runtime or test filters.

- **Official score:** 37.13%, or 730 detected / 1,966 valid mutants, with 476 uncovered and no timeouts. This exceeds the 5% tool threshold and the unchanged 5.80% effective baseline floor (5.9% less 0.10 percentage points).
- **Assertion-kill rate:** 48.99%, or 730 killed / 1,490 tested mutants. The other 760 tested mutants survived. This is not the official score.
- **Scope reconciliation:** The CLI generated 29,929 mutants and the JSON reporter emitted 2,541 rows. The exact omitted counts are 25,374 ignored and 2,014 compile errors. Neither group contributes to the official denominator or to assertion kills.

The hosted wrapper stopped at its old equality check after Stryker completed, so it did not publish a native receipt. The updated validator replayed the original [hosted artifact](https://github.com/joefrancisGA/ArchLucid/actions/runs/46317790347/artifacts/15333272533) offline against the exact checkout and unchanged baseline, and passed both the evidence check and the baseline comparison. The report SHA-256 is `124ff130142f17a91e93fd553a2241c450f35cadb7d3e9c34722b2313c1047f7` and the console SHA-256 is `59f0d9d877202e33744c35f00e30adc6a1d6cd7d517a77fd7ce495f9e3d04756`. This is one target's result, not a matrix pass or a cross-scope improvement claim.

Full table: **[TEST_STRUCTURE.md](TEST_STRUCTURE.md)** (Stryker configs).

## Commands

From the repository root:

```bash
dotnet tool restore
dotnet dotnet-stryker -s ArchLucid.sln
dotnet dotnet-stryker -f stryker-config.application.json -s ArchLucid.sln
dotnet dotnet-stryker -f stryker-config.agentruntime.json -s ArchLucid.sln
dotnet dotnet-stryker -f stryker-config.decisioning.json -s ArchLucid.sln
dotnet dotnet-stryker -f stryker-config.persistence-coordination.json -s ArchLucid.sln
dotnet dotnet-stryker -f stryker-config.api.json -s ArchLucid.sln
dotnet dotnet-stryker -f stryker-config.application-commit-critical-paths.json -s ArchLucid.sln
```

## API target (advisory ratchet)

`stryker-config.api.json` is the newest target. Its baseline of **55.0** and `thresholds.break = 55` are intentionally lower than the **70** used by the older modules: the `ArchLucid.Api` assembly is dominated by HTTP wiring (controllers, middleware, model binding, problem-details mapping) which has a high mutant density relative to assertion-rich domain code.

**Why advisory:** the new target is added to the scheduled matrix but is treated as advisory in practice — failures should be triaged as test gaps, not merge blockers, until the baseline has been ratcheted at least twice. The intended ratchet sequence is:

1. Land the next ArchLucid.Api coverage uplift PR (more controller / middleware unit tests).
2. Run `python3 scripts/ci/refresh_stryker_baselines.py --only Api --merge-existing` from the repo root after `dotnet tool restore`.
3. Commit the updated `stryker-baselines.json` (the script floors to one decimal and writes `_measuredDate`).
4. Repeat at the next coverage uplift; once the measured score sits comfortably above **65**, raise `thresholds.break` in `stryker-config.api.json` to **65** in a follow-up PR.

The long-term target is to bring the API config in line with the other modules at **70 / 70**, but only as observed scores justify each step.

## Scheduled CI

GitHub Actions workflow **`.github/workflows/stryker-scheduled.yml`** runs weekly (and on **workflow_dispatch**), restores tools, runs Stryker against **`ArchLucid.sln`**, asserts the JSON report’s score against **`scripts/ci/stryker-baselines.json`**, and uploads **`StrykerOutput`** as an artifact for review.

**HTML** and **JSON** reports are emitted under `StrykerOutput` (nested timestamp folder; **`mutation-report.json`** is discovered via glob in the assert script).

## Per-PR differential

Workflow **`.github/workflows/stryker-pr.yml`** is manual-only and is not a merge requirement. Select the repository branch or tag that contains the intended head and this workflow revision. Enter its full lowercase commit SHA in **`head_sha`** and a distinct full ancestor commit SHA in **`base_sha`**. For a topic branch, use the intended merge-base commit if the comparison branch has moved. If the selected ref has moved since you copied the head, the planner rejects the mismatch before allocating mutation runners.

| Step | Behavior |
|------|----------|
| **Plan** | `scripts/ci/stryker_pr_plan.py` validates both revisions, then diffs `base...head` and maps touched paths to the same **ten** available targets as the weekly matrix. Changes outside mapped paths do not start mutation jobs. |
| **Triggers full matrix** | Any `stryker-config*.json` at repo root, `stryker-baselines.json`, assert script, this planner, `stryker-pr.yml` / `stryker-scheduled.yml`, or `.config/dotnet-tools.json`. |
| **Run** | Each selected job checks out the planned head and verifies it before restoring dependencies. `stryker_evidence.py` uses the planned base with the pinned Stryker CLI, requires a healthy nonempty initial test run, and seals the scoped report with its revision evidence. |
| **Assert** | The existing score verifier uses the same planned base, with **`--allow-zero-denominator`** only for verified no-in-scope-mutant runs. A failed execution or unsupported report fails the manual workflow. There is no change to the weekly matrix or score thresholds. |

**Concurrency:** one manual run at a time. A new dispatch cancels the prior manual run. Plan and execution use full repository history with read-only checkout permissions. To analyze a fork change in this lane, the intended commit must be available on a selectable branch or tag in this repository.

## CI

Mutation testing is **not** part of the default merge-blocking **`ci.yml`** pipeline: it is slower than the Tier 1 “fast core” suite. Use the **PR differential** workflow above for early feedback, the **weekly** scheduled workflow for full regression, or run locally when changing critical persistence or security code.

## Security / cost

- Runs are **CPU-heavy**; avoid parallel mutation on tiny dev VMs.
- No secrets are required; Stryker does not call Azure.

## Baseline ratchet policy

Baselines in **`scripts/ci/stryker-baselines.json`** should only move **up** — never lowered without a product decision. When the next scheduled Stryker run succeeds, refresh baselines using **`python3 scripts/ci/refresh_stryker_baselines.py`** and commit the result. This creates a ratchet effect: each green run raises the floor and prevents future regressions.

Current target: raise all modules to **70+** (aligned with **`thresholds.break`**) by end of Q2 2026. Track progress by comparing baseline values after each weekly run.

## Reliability

Flaky tests will show as “survived” or inconsistent mutants. Fix test isolation before trusting mutation scores.

On **Windows**, stop other **`dotnet test`** / **`testhost`** processes before local Stryker runs; locked **`bin\Debug\*.dll`** copies under unrelated test projects can make Stryker’s compile step fail with “file is being used by another process.” Prefer **scheduled CI** or **`workflow_dispatch`** on **`.github/workflows/stryker-scheduled.yml`** for the heavy scoped target **`ApplicationCommitCriticalPaths`** — see **[`docs/testing/MUTATION_TESTING_CRITICAL_PATHS.md`](../testing/MUTATION_TESTING_CRITICAL_PATHS.md)**.
