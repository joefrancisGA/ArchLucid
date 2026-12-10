# FND-164 engineering closeout — PersistenceCoordination mutation evidence

**Status:** Engineering **closed** for the verified **PersistenceCoordination** slice (2026-12-10). Maps to test-governance **TG-AUD-02** (mutation evidence and denominator honesty). Canonical narrative and pinned hosted replay: [`MUTATION_TESTING_STRYKER.md`](../library/MUTATION_TESTING_STRYKER.md) § “FND-164 PersistenceCoordination closeout”.

## Verified scope (one matrix label)

| Item | Value |
| --- | --- |
| Stryker config | `stryker-config.persistence-coordination.json` — `ArchLucid.Persistence` **Coordination/** (excluding `Dapper*`), non-integration `ArchLucid.Persistence.Tests` |
| Matrix label | **PersistenceCoordination** |
| Committed baseline | **`scripts/ci/stryker-baselines.json`** → `PersistenceCoordination.mutationScore` **5.9** (unchanged by this closeout) |
| Config thresholds | **`thresholds.break` / `low` / `high`** remain **5** / **5** / **80** (unchanged) |
| Assert tolerance | Scheduled and replay paths use **0.10** percentage points below committed baseline → effective floor **5.80%** for this label |

This closeout records engineering acceptance of **scoring, evidence validation, and denominator reconciliation** for that label only. It is **not** a claim that the full ten-target scheduled matrix passed on the closeout date, and it does **not** refresh `stryker-baselines.json` or ratchet thresholds.

## Hosted evidence (replay, not re-run)

Engineering closure relies on **offline replay** of the pinned hosted artifact (no fresh Stryker execution in this closeout PR).

| Reference | Link |
| --- | --- |
| Target Stryker run | [Actions run 46317790347](https://github.com/joefrancisGA/ArchLucid/actions/runs/46317790347) on `965100ba3d30c4a6f2107147420176a181b67386` (Stryker.NET **4.16.0**, **3,581** tests discovered) |
| Non-integration test baseline | [Actions run 46314920178](https://github.com/joefrancisGA/ArchLucid/actions/runs/46314920178) (all **3,581** executed after UTC fixture corrections) |
| Mutation report artifact | [Artifact 15333272533](https://github.com/joefrancisGA/ArchLucid/actions/runs/46317790347/artifacts/15333272533) |
| Report SHA-256 | `124ff130142f17a91e93fd553a2241c450f35cadb7d3e9c34722b2313c1047f7` |
| Console log SHA-256 | `59f0d9d877202e33744c35f00e30adc6a1d6cd7d517a77fd7ce495f9e3d04756` |

The updated evidence validator replayed the artifact at the exact checkout against the unchanged baseline and passed **evidence** and **baseline comparison**. The historical hosted wrapper stopped before publishing a native receipt; replay closes that gap without changing production behavior.

## Score semantics (official vs assertion-kill)

| Metric | PersistenceCoordination hosted result | Notes |
| --- | --- | --- |
| **Official mutation score** | **37.13%** — 730 detected / 1,966 valid mutants (476 uncovered, no timeouts) | Matches pinned Stryker denominator: `(Killed + Timeout) / (Killed + Timeout + Survived + NoCoverage)` |
| **Assertion-kill rate** | **48.99%** — 730 killed / 1,490 **tested** mutants (760 survived) | **Not** the official score; reported separately per TG-AUD-02 |
| Scope reconciliation | CLI generated **29,929** mutants; JSON inventory **2,541** rows; **25,374** ignored + **2,014** compile errors omitted from official denominator | Neither omitted group counts as detected or assertion kills |

Hosted result exceeded the **5%** tool `thresholds.break` and the **5.80%** effective regression floor (**5.9** − **0.10** pp).

## Shipped controls (repository)

| Area | Evidence |
| --- | --- |
| Official vs assertion metrics | `scripts/ci/stryker_evidence.py` — inventory reconciliation, console/report digests |
| Baseline regression guard | `scripts/ci/assert_stryker_score_vs_baseline.py` |
| Scheduled matrix inclusion | `.github/workflows/stryker-scheduled.yml` — **PersistenceCoordination** target |
| Score/denominator policy doc | `MUTATION_TESTING_STRYKER.md` § “Score evidence and denominator” + FND-164 section |

## Relationship to FND-169

**FND-169** (TG-AUD-07) closed differential dispatch, **ten**-target `FULL_MATRIX` / `stryker-baselines.json` parity, and manual `stryker-pr.yml` inputs — see [`FND169_ENGINEERING_CLOSEOUT.md`](FND169_ENGINEERING_CLOSEOUT.md). Per-PR automatic mutation remains **off** by policy; this closeout does not expand the mutation matrix or enable per-PR auto-mutation.

## Contract tests

There is **no** dedicated `test_fnd164_*.py` or FND-164-named smoke module. The library FND-164 section does not name additional unittest targets beyond the shared mutation-governance suite.

Governance contract tests that enforce TG-AUD-02 score/denominator behavior (including separate official score vs assertion-kill reporting):

| Module | Role |
| --- | --- |
| `scripts/ci/tests/test_assert_stryker.py` | Independent fixtures for inventory metrics, nested-score rejection, evidence gates, baseline assert behavior |

`PersistenceCoordination` scheduled-matrix registration is covered indirectly by `scripts/ci/tests/test_stryker_scheduled_matrix.py` and baseline label inventory in the same suite tree (**FND-169** scope).

### Verification (closeout PR)

```bash
python3 -m unittest scripts.ci.tests.test_assert_stryker -v
```

## Out of scope (unchanged)

- **FND-169** differential dispatch changes, new Stryker targets, or **FULL_MATRIX** expansion beyond existing ten labels.
- **FND-151–156** attacker-state work.
- **FND-200–205** evidence-bound closure pilot.
- Lowering **`stryker-baselines.json`** or `thresholds.break` without product decision.
- Production changes in **PersistenceCoordination** unless a doc/test mismatch required a minimal fix (none for this docs-only closeout).