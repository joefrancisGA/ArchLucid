> **Scope:** ADR 0135 — FND-030 autonomous controller state machine exchange (schema only).

# ADR 0135: FND-030 autonomous controller state machine

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

FND-029 delivers sandboxed remediation **executor envelopes** with gated intents. The active backlog row **FND-030** asks for an **autonomous controller state machine**: an idempotent, resumable plan-act-verify cycle with bounded authority.

This ADR closes **FND-030** at a read-only **controller document** that declares authority bounds, controller cycles, phase steps, idempotency keys, and integrity status against FND-029 intents—without running workers, queues, or production remediation.

## Decision

Accept **`schemas/architecture/autonomous-controller-state-machine/1.0.0.schema.json`**, catalog record `architecture.autonomous-controller-state-machine`, and reference validation in `scripts/integration/fnd030_autonomous_controller_state_machine.py`.

**Controller rules (v1.0.0):**

- `authorityBounds` cap `maxActsPerCycle`, `maxConcurrentCycles`, and `requireVerifyBeforeNextAct` with `autonomyTier` through `stage_only` in v1.
- `controllerCycles` include ordered plan → act → verify steps with `idempotencyKey` and `cycleIntegrityStatus`.
- `resumable` and `simulationOnly` are contract flags marking offline controller envelopes.

**Explicit non-decisions:** no durable workflow host, no HITL approval console (FND-031), no live actuators, and no production deploy authority.

## Consequences

- **Positive:** FND-030 engineering row closes at controller schema scope; downstream rows can reference valid cycles and resume tokens.
- **Follow-up:** Production controller workers and policy-as-code autonomy tiers (FND-032) remain separate authorized work.