# Diagram AI usability wave acceptance (2026-09-13)

Kernel: **LLM Mermaid is not the diagram of record.** Structured `ArchitectureDiagramModel` compiles to Mermaid via `architectureDiagramModelToMermaid`. Vision ingest remains **opt-in** (`DiagramVisionOptions.Enabled` default **false**).

## DAU status (from tree)

| ID | Title | Status |
| --- | --- | --- |
| DAU-01 | ADR 0101 compile-to-controls | Shipped (prior) |
| DAU-02 | Ask DiagramViewPlan | Shipped (prior) |
| DAU-03 | Workbench apply + density coach | Shipped (prior) |
| DAU-04 | Smart camera focus | Shipped (prior) |
| DAU-05 | Walkthrough and click-to-explain | Shipped (prior) |
| DAU-06 | Path highlight trace | Shipped (prior) |
| DAU-07 | Finding spotlight narration (dual pane) | Shipped (prior) |
| DAU-08 | Reconcile MatchKind overlay on canvas | Shipped (this branch) |
| DAU-09 | NL patches on model | Shipped (prior + accept provenance / compound add+connect) |
| DAU-10 | Inferred notes + regenerate merge | Shipped (explicit take-incoming per conflict) |
| DAU-11 | Vision opt-in desk | Shipped (host probe + desk wiring) |
| DAU-12 | Honesty ratchet + acceptance | Shipped (this document + tests) |

## Done tests (kernel)

- `archlucid-ui/src/lib/architecture/apply-architecture-diagram-patches.test.ts`
- `archlucid-ui/src/lib/architecture/propose-architecture-diagram-patches-from-text.test.ts`
- `archlucid-ui/src/lib/architecture/finalize-architecture-diagram-patches-for-accept.test.ts`
- `archlucid-ui/src/lib/architecture/merge-architecture-diagram-versions.test.ts`
- `archlucid-ui/src/components/architecture/ArchitectureDiagramInferredPanel.test.tsx`
- `archlucid-ui/src/components/architecture/ArchitectureDiagramRegenerateMergeDialog.test.tsx`
- `archlucid-ui/src/lib/architecture/filter-vision-diagram-ingest-selection.test.ts`
- `archlucid-ui/src/lib/architecture/probe-diagram-vision-host-enabled.test.ts`
- `archlucid-ui/src/components/architecture/ArchitectureDiagramVisionInterpretDialog.test.tsx`
- `archlucid-ui/src/lib/architecture-spine/architecture-review-diagram-input-contract.test.ts`
- `archlucid-ui/src/lib/architecture/diagram-ai-usability-honesty.test.ts`
- `ArchLucid.Core.Tests/Configuration/DiagramVisionOptionsTests.cs`
- `archlucid-ui/src/lib/architecture/architecture-diagram-camera-focus.test.ts`
- `archlucid-ui/src/lib/infra-evidence/apply-diagram-view-plan-to-search.test.ts`
- `archlucid-ui/src/lib/infra-evidence/build-diagram-walkthrough.test.ts`
- `archlucid-ui/src/lib/infra-evidence/resolve-infra-evidence-outline-node-provenance-class.test.ts`
- `archlucid-ui/src/lib/architecture/build-architecture-diagram-walkthrough.test.ts`
- `archlucid-ui/src/lib/architecture/build-finding-diagram-spotlight.test.ts`
- `archlucid-ui/src/lib/architecture/architecture-findings-dual-pane.test.ts`
- `archlucid-ui/src/components/architecture/ArchitectureFindingsDualPane.test.tsx`
- `archlucid-ui/src/lib/infra-evidence/diagram-reconcile-overlay.test.ts`
- `archlucid-ui/src/lib/infra-evidence/diagram-reconcile-inventory-match-overlay.test.ts`
- `archlucid-ui/src/lib/infra-evidence/infra-evidence-diagram-reconcile-explanation.test.ts`
- `archlucid-ui/src/lib/infra-evidence/infra-evidence-diagrams-filter-url.test.ts`
- `ArchLucid.ArtifactSynthesis.Tests` (`DiagramVisiblePathFinder`)
- `archlucid-ui/src/lib/infra-evidence/diagram-visible-path-finder.test.ts`
- `archlucid-ui/src/lib/infra-evidence/resolve-diagram-outline-path-endpoint.test.ts`

## Residuals (honest)

- C4 morph, change-impact preview, declaration-omission conversation, sponsor display names, snapshot walkthrough, unlabeled-shape namer, infinite canvas — **not started** in this wave close-out.
- IDG / IDH completeness — unchanged; not claimed here.

## Pointers

- Wave index: `.cursor/prompts/diagram-ai-usability-00-index.md`
- Contract: `docs/library/ARCHITECTURE_REVIEW_DIAGRAM_INPUT_CONTRACT.md`
- ADR: `docs/architecture/adrs/0101-diagram-model-not-llm-mermaid.md` (when present on trunk)