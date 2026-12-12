> **Scope:** ADR 0162 — FND-057 open-core licensing decision (schema only).

# ADR 0162: FND-057 open-core versus proprietary licensing decision

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

Customer ROI metrics (FND-056) may report **roi_metrics_gap**. FND-057 covers licensing, IP, contribution policy, and business incentives at planning scope only.

## Decision

Accept `schemas/architecture/open-core-licensing-decision/1.0.0.schema.json`, catalog `architecture.open-core-licensing-decision`, and `scripts/integration/fnd057_open_core_licensing_decision.py`.

- `licensing_gap` when ROI is `roi_metrics_gap`.
- `licensing_decision_ready` when ROI is `roi_metrics_ready`.
- `openCoreLicensingDecisionPlanningOnly: true`.

**Non-decisions:** no SPDX file publication or contributor license assignment automation.

## Consequences

FND-058 supply-chain rows can reference stable licensing verdict enums.