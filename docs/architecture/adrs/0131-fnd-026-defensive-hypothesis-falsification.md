> **Scope:** ADR 0131 — FND-026 defensive hypothesis falsification exchange (schema only).

# ADR 0131: FND-026 defensive hypothesis and falsification engine

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

FND-016 through FND-025 establish topology, temporal, control, sensitivity, identity, discovery, and threat-intel contract exchanges. The active backlog row **FND-026** asks for a defensive hypothesis and falsification engine that tests competing vulnerability hypotheses and reports uncertainty.

Production exploit verification, dynamic scanning, and buyer-facing verdict automation are out of scope for this foundations wave. This ADR closes **FND-026** at a read-only **hypothesis falsification report** exchange that records competing sets, hypothesis status, falsification checks, and aggregate uncertainty without operating a live verification engine.

## Decision

Accept **`schemas/architecture/defensive-hypothesis-falsification/1.0.0.schema.json`**, catalog record `architecture.defensive-hypothesis-falsification`, and reference enrichment in `scripts/integration/fnd026_defensive_hypothesis_falsification.py`.

**Report rules (v1.0.0):**

- `competingHypothesisSets` group two or more `hypothesisIds` under one investigative question.
- `hypotheses` carry `vulnerabilityClass`, `status`, and `confidence`.
- `falsificationChecks` record `checkKind`, `result`, and `evidenceRefs`; reference enrichment maps `falsifies` / `supports` / `inconclusive` to hypothesis status.
- `offline_fixture` checks are valid for engineering without live attack traffic.
- Documents are `readOnly=true` analytical artifacts.

**Explicit non-decisions:** no automated exploit execution, no production finding closure, no replacement for human adjudication on buyer-visible verdicts.

## Consequences

- **Positive:** FND-026 engineering row closes at falsification-report schema scope; FND-027 remediation planning can reference supported vs falsified hypotheses.
- **Follow-up:** Live falsification harnesses and adversarial evaluation remain under later FND rows (for example FND-034/FND-035) and owner-authorized cohorts.