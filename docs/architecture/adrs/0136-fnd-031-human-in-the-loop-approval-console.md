> **Scope:** ADR 0136 — FND-031 human-in-the-loop approval console exchange (schema only).

# ADR 0136: FND-031 human-in-the-loop approval console

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

FND-029 and FND-030 define sandbox executor gates and controller cycles. The active backlog row **FND-031** asks for a **human-in-the-loop approval console** with impact summaries, explainability, approval evidence, and separation of duties.

This ADR closes **FND-031** at a read-only **console document** that bundles impact summaries, explainability blocks, approval evidence artifacts, and SoD verification outcomes—without shipping operator UI or enforcing production approvals.

## Decision

Accept **`schemas/architecture/human-in-the-loop-approval-console/1.0.0.schema.json`**, catalog record `architecture.human-in-the-loop-approval-console`, and reference enrichment in `scripts/integration/fnd031_human_in_the_loop_approval_console.py`.

**Console rules (v1.0.0):**

- `impactSummaries` declare per-intent headlines, tiers, targets, and `coverageStatus`.
- `explainabilityBlocks` tie rationale and evidence citations to intents with explicit limitations.
- `approvalEvidenceBundles` capture approver decisions with artifact references.
- `sodVerifications` record pass/fail SoD checks against FND-029 policies.
- `advisoryOnly` marks the exchange as non-authoritative for production gating.

**Explicit non-decisions:** no product console UI, no workflow engine, no notification delivery, and no bypass of FND-029 executor gates.

## Consequences

- **Positive:** FND-031 engineering row closes at console-envelope schema scope; FND-032 autonomy tiers can reference complete impact coverage.
- **Follow-up:** Buyer-facing approval UX and ITSM integrations remain product/GTM decisions outside this exchange.