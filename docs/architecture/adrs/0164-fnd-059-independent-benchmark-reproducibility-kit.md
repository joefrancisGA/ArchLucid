> **Scope:** ADR 0164 — FND-059 independent benchmark reproducibility kit (schema only).

# ADR 0164: FND-059 independent benchmark and reproducibility kit

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

Supply-chain signed artifacts (FND-058) may report **supply_chain_gap**. FND-059 covers representative datasets, repeatable scoring, and third-party review packs at planning scope only.

## Decision

Accept `schemas/architecture/independent-benchmark-reproducibility-kit/1.0.0.schema.json`, catalog `architecture.independent-benchmark-reproducibility-kit`, and `scripts/integration/fnd059_independent_benchmark_reproducibility_kit.py`.

- `benchmark_gap` when supply-chain is `supply_chain_gap`.
- `benchmark_kit_ready` when supply-chain is `supply_chain_ready`.
- `independentBenchmarkReproducibilityKitPlanningOnly: true`.

**Non-decisions:** no public leaderboard, no automated third-party review scheduling.

## Consequences

FND-060 ADR succession rows can reference stable benchmark verdict enums.