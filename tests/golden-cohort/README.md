# Golden cohort (N=20)

**Canonical contract:** [`docs/library/GOLDEN_COHORT_RELOCK_VS_RUBBER_STAMP_CONTRACT.md`](../../docs/library/GOLDEN_COHORT_RELOCK_VS_RUBBER_STAMP_CONTRACT.md) (**TB-1172** **Done**). See also [`MANIFEST_DUAL_HASHER_PROJECTION_EVOLUTION_CONTRACT.md`](../../docs/library/MANIFEST_DUAL_HASHER_PROJECTION_EVOLUTION_CONTRACT.md) (**TB-1156**).

This directory holds the **fixed cohort definition** used for nightly drift detection against the **simulator** agent path (and optionally a dedicated Azure OpenAI deployment when `ARCHLUCID_GOLDEN_COHORT_REAL_LLM=true` — budget approval required; see `docs/PENDING_QUESTIONS.md` item 15). **`budget.config.json`** pins the **$50/month** cap and **warn/kill** ratios for the real-LLM path; see [`docs/runbooks/GOLDEN_COHORT_BUDGET.md`](../runbooks/GOLDEN_COHORT_BUDGET.md) and [`scripts/golden_cohort_budget_probe.py`](../../scripts/golden_cohort_budget_probe.py).

**Canonical Azure OpenAI model (operator 2026-12-11):** **`gpt-6.1-terra`** (version `2026-10-26`) for real-LLM cohort quality scoring parity (Economy **`gpt-5.6-luna`**, Premium **`gpt-5.6-sol`**). Prior Standard lock was **`gpt-5.6-terra`** (2026-07-31). Host **`AzureOpenAI:DeploymentName`** binds to whichever Azure portal **deployment** label targets GPT-6.1 Terra; `budget.config.json` **`deploymentName`** is bookkeeping for operators (typically matches that label) and **`baselineModelSku`** names the model — see [**`docs/runbooks/GOLDEN_COHORT_REAL_LLM_GATE.md`**](../../docs/runbooks/GOLDEN_COHORT_REAL_LLM_GATE.md) **section 10**.

**`usage-mtd.json`** is an append-only ledger populated when the budget probe runs with `--usage-ledger` (see `.github/workflows/golden-cohort-nightly.yml`); CI uploads it as an artifact rather than auto-committing repo changes.

**Simulator vs real LLM drift (measure-only):** run the manual GitHub Actions workflow **`golden-cohort-simulator-real-drift`** (or execute **`SimulatorVsRealDriftTests`** locally with `ARCHLUCID_REAL_AOAI_TEST_*`). Outputs land under **`drift-reports/`** (gitignored `*-drift.json`), append **`drift-trend.jsonl`**, and regenerate **`DRIFT_SUMMARY.md`** — see **`drift-reports/README.md`**.

## Selection rationale

The 20 scenarios span common enterprise architecture patterns ArchLucid sees in pilots:

- Cost + topology tension (multi-region, data-heavy, GPU, IoT).
- Compliance-heavy boundaries (PCI, health, multi-tenant isolation).
- Integration complexity (SAP, mainframe, edge manufacturing).
- Operability (DR, secrets posture, FinOps).

Categories listed per item are **expected high-level finding buckets** for regression asserts once manifest outputs are stable.

## Baseline SHAs

The [December 1 drift investigation](../../docs/quality/golden-cohort-gc001-2026-12-01.md)
reproduces all 20 hash differences and explains the unavailable legacy category
evidence. Its offline verifier is diagnostic only and does not modify this lock.

`expectedCommittedManifestSha256` carries the **canonical Simulator-path** committed-manifest **content** SHA-256 (lowercase hex) for each cohort row — see `GoldenManifestFingerprint.ComputeContentSha256Hex`. Nightly drift compares fresh simulator runs to these values when the repository variable `ARCHLUCID_GOLDEN_COHORT_BASELINE_LOCKED` is `true`.

### Authority contract (scheduled, beside this lock)

`cohort-authority-contract` on `golden-cohort-nightly` runs the existing `AuthorityGoldenCohortEvidenceTests` through `scripts/ci/run_disposable_api_sql_smoke.sh`. It leaves `cohort.json` and the November Simulator lock unchanged. The job summary artifact is `golden-cohort-authority-contract`.

| Check | What a pass means |
| --- | --- |
| Pinned App Service and Azure SQL | Both resource ids appear on the sealed coverage rows. Removing the database leaves no SQL row and no finding that cites that database. |
| Optional inventory missing | The named Azure inventory check is held. The snapshot does not invent that engine's finding. |
| Policy requires inventory | Create fails before a manifest is sealed. |
| Typed inventory zip | The sealed findings snapshot contains one cited storage-baseline finding. |
| Golden brief with no inventory | The committed manifest carries the requested target platforms. No azure-extractor evidence pin is present. |

`cohort-simulator-drift` still compares fresh runs with the November lock. While Authority output differs from that lock, that job stays red. The red result is the cutover signal.

After two scheduled successes of `cohort-authority-contract` on the same product behavior, an owner can open a new baseline file. That decision uses a fresh `ARCHLUCID_GOLDEN_COHORT_BASELINE_LOCK_APPROVED` ack and a follow-up PR that names the product change. The December drift actuals stay diagnostic.

### Locked baseline (Simulator) — 2026-11-02

| Field | Value |
|-------|--------|
| **Lock date (UTC)** | 2026-11-02 |
| **Fingerprint** | `GoldenManifestFingerprint.ComputeContentSha256Hex` (excludes per-run `RunId`, `Metadata.CreatedUtc`, `Metadata.DecisionTraceIds`; inventory binds artifact name / content type / producer only — no `CapturedUtc`, no identity-bearing `ContentHashSha256`) |
| **Capture method** | Re-lock from CI `GoldenCohortSimulatorDriftTests` actual content SHAs. Scheduled runs [41279592379](https://github.com/joefrancisGA/ArchLucid/actions/runs/41279592379) (2026-11-01) and [41398487386](https://github.com/joefrancisGA/ArchLucid/actions/runs/41398487386) (2026-11-02) produced **identical** 20/20 actuals (Hasher B stable after #5727). Categories unchanged: Compliance, Cost, Critic, Topology. Prior 2026-07-25 lock predated wave-14 inventory binding and Hasher B include-set changes #5352 / #5727 (TB-1172 intentional re-lock, not a rubber stamp) |
| **API mode** | `AgentExecution__Mode=Simulator`, `ARCHLUCID_GOLDEN_COHORT_REAL_LLM=false` |
| **Storage** | `ArchLucid__StorageProvider=InMemory` (E2E drift job) |
| **Simulator payload stability** | `FakeScenarioFactory` uses SHA-256–derived stable ids per `(runId, taskId, slot)` and a fixed synthetic `CreatedUtc` (2024-06-01 UTC) so agent payloads stay repeatable; cohort SHAs use the content hasher so commit-path run identity cannot break the lock |

Operator command (PowerShell):

```powershell
$env:ARCHLUCID_GOLDEN_COHORT_BASELINE_LOCK_APPROVED = "true"
$env:ARCHLUCID_GOLDEN_COHORT_REAL_LLM = "false"
dotnet run --project ArchLucid.Cli -- golden-cohort lock-baseline --write
```

### Owner approval (2026-04-21)

**Lock is approved.** `docs/PENDING_QUESTIONS.md` item 33 was resolved on 2026-04-21 — the operator may run the lock-baseline command against the Simulator path on a build host. The approval is **single-shot**: it covers the next operator-initiated lock only, not subsequent re-locks.

### Operator runbook (one-time lock)

Run on a build host with the .NET SDK installed and a SQL instance available. The command refuses to write unless **both** the env-var ack **and** Simulator mode are present.

```powershell
# Windows (PowerShell)
$env:ARCHLUCID_GOLDEN_COHORT_BASELINE_LOCK_APPROVED = "true"
$env:ARCHLUCID_AGENT_EXECUTION_MODE = "Simulator"
$env:ARCHLUCID_GOLDEN_COHORT_REAL_LLM = "false"
dotnet run --project ArchLucid.Cli -- golden-cohort lock-baseline --write
```

```bash
# Linux / macOS
export ARCHLUCID_GOLDEN_COHORT_BASELINE_LOCK_APPROVED=true
export ARCHLUCID_AGENT_EXECUTION_MODE=Simulator
export ARCHLUCID_GOLDEN_COHORT_REAL_LLM=false
dotnet run --project ArchLucid.Cli -- golden-cohort lock-baseline --write
```

After the SHAs are written and committed:

1. Open a PR with the cohort.json changes.
2. **Owner-only (one step):** in GitHub → **Settings** → **Secrets and variables** → **Actions** → **Variables**, set **`ARCHLUCID_GOLDEN_COHORT_BASELINE_LOCKED`** to **`true`**. The assistant cannot set repository variables from the repo; CI and this README assume the owner performs this once after verifying non-placeholder SHAs on `main`.
3. The next **scheduled** `golden-cohort-nightly` run (not the PR path) picks up the drift assertion automatically (the `cohort-simulator-drift` job is gated on that variable and skips `pull_request`).

## Automation

- Contract test: `ArchLucid.Application.Tests` — `GoldenCohortContractTests` (always runs; validates shape and 64-hex SHAs).
- **Merge-blocking guard:** `python scripts/ci/assert_golden_cohort_baseline_locked.py` runs in **CI** with `ARCHLUCID_GOLDEN_COHORT_BASELINE_LOCKED=true` so a PR cannot restore placeholder SHAs while the repository treats the baseline as locked.
- Drift report artifact: `docs/quality/golden-cohort-drift-latest.md` (overwritten by CI when the drift job runs; previous runs archived under `docs/quality/archive/`).
- Determinism reinforcement: `ArchLucid.AgentRuntime.Tests` — `GoldenCohortSimulatorDeterminismTests` (Simulator path returns identical agent payloads for each cohort row over **N=10** repetitions).
- Real-LLM cohort run is still gated on **`ARCHLUCID_GOLDEN_COHORT_REAL_LLM=true`** plus injected Azure OpenAI secrets on a protected GitHub Environment — see `docs/PENDING_QUESTIONS.md` item 15 / 25 (owner budget approval). **Do not** enable `ARCHLUCID_GOLDEN_COHORT_REAL_LLM` or the placeholder `cohort-real-llm-gate` job without explicit owner budget + provisioning steps.
