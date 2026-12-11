> **Scope:** ADR 0156 — FND-051 disaster recovery and kill switch exchange (schema only).

# ADR 0156: FND-051 disaster recovery and kill switch

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

Observability and SLO framework planning (FND-050) may report **observability_gap** before latency and safety SLOs are framework-ready. The active backlog row **FND-051** asks for **disaster recovery and kill switch** controls: fail-safe stop, rollback, emergency disable, and operator recovery.

This ADR closes **FND-051** at a read-only **recovery control document** linked to FND-050 observability verdicts—without executing live failover, kill switches, or automated rollback.

## Decision

Accept **`schemas/architecture/disaster-recovery-kill-switch/1.0.0.schema.json`**, catalog record `architecture.disaster-recovery-kill-switch`, and reference assembly in `scripts/integration/fnd051_disaster_recovery_kill_switch.py`.

**Recovery rules (v1.0.0):**

- `recoveryControls` declare fail-safe stop, rollback, emergency disable, and operator recovery scopes.
- `recovery_gap` when observability is `observability_gap`.
- `recovery_plan_ready` when observability is `slo_framework_ready`.
- `disasterRecoveryKillSwitchPlanningOnly: true` on every document.

**Explicit non-decisions:** no automated failover drills, no production kill-switch triggers, and no silent rollback execution.

## Consequences

- **Positive:** FND-051 engineering row closes at recovery-plan schema scope; data-residency rows can reference stable recovery verdict enums.
- **Follow-up:** Live operator runbooks and break-glass automation remain platform work outside this exchange.