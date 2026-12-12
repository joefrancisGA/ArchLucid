> **Scope:** ADR 0163 — FND-058 supply-chain signed artifacts (schema only).

# ADR 0163: FND-058 supply-chain security and signed artifacts

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

Open-core licensing (FND-057) may report **licensing_gap**. FND-058 covers SBOM, SLSA-style provenance, dependency integrity, and release signing at planning scope only.

## Decision

Accept `schemas/architecture/supply-chain-signed-artifacts/1.0.0.schema.json`, catalog `architecture.supply-chain-signed-artifacts`, and `scripts/integration/fnd058_supply_chain_signed_artifacts.py`.

- `supply_chain_gap` when licensing is `licensing_gap`.
- `supply_chain_ready` when licensing is `licensing_decision_ready`.
- `supplyChainSignedArtifactsPlanningOnly: true`.

**Non-decisions:** no CI signing, no dependency scanning automation.

## Consequences

FND-059 benchmark kit rows can reference stable supply-chain verdict enums.