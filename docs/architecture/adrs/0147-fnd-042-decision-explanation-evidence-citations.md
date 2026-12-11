> **Scope:** ADR 0147 — FND-042 decision explanation and evidence citations exchange (schema only).

# ADR 0147: FND-042 decision explanation and evidence citations

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

Agent memory safeguards (FND-041) may require human review before learning commits. The active backlog row **FND-042** asks for **decision explanation and evidence citations**: reproducible rationale, source links, and stated limitations.

This ADR closes **FND-042** at a read-only **explanation document** linked to FND-041 memory verdicts—without rendering buyer UI copy or mutating finding records.

## Decision

Accept **`schemas/architecture/decision-explanation-evidence-citations/1.0.0.schema.json`**, catalog record `architecture.decision-explanation-evidence-citations`, and reference assembly in `scripts/integration/fnd042_decision_explanation_evidence_citations.py`.

**Explanation rules (v1.0.0):**

- Each `rationaleBlock` lists `evidenceCitationIds` that must exist on `evidenceCitations`.
- `limitationDisclosures` include routing fallback and memory review gate notes when applicable.
- `citations_required` when memory learning is `human_review_required` despite valid citation linkage.
- `reproducibleExplanationOnly: true` on every document.

**Explicit non-decisions:** no automated narrative generation, no citation scraping from live connectors in this exchange, and no override of proof/sponsor labeling invariants.

## Consequences

- **Positive:** FND-042 engineering row closes at explanation-package schema scope; cost-aware analysis rows can reference stable explanation verdict enums.
- **Follow-up:** Product explanation rendering remains UI work outside this exchange.