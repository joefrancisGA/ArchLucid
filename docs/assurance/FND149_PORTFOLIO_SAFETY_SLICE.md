# FND-149 — portfolio safety gating (engineering slice 1)

**Status:** In progress (2026-12-09). **Backlog:** `ACTIVE_TECHNICAL_BACKLOG.md` **FND-149**.

## Delivered in slice 1

- Portfolio compare sets `secondOrderBlocksRecommendation` and withholds `bestReadyOptionId` when `secondOrderAdvisoryGaps` include `shared_failure_domain:*` (FND-147 pairs).

## Explicitly not claimed

- Introduced attack-path or privilege concentration in the Pareto objective.
- Automatic compensating-control recommendations.

## Delivered in slice 2

- Portfolio compare `includeRecordedConcentrationPreview` projects graph contingencies (FND-148) into `secondOrderAdvisoryGaps` (`concentration_completeness:*`, `concentration_definite:*`).
- `secondOrderBlocksRecommendation` and `second_order_concentration_risk` when definite critical outages appear.

## Delivered in slice 3

- Compare **`concentrationContingencies`** (bounded explicit N-1/N-2 loss sets) merged with optional recorded-graph contingencies.

## Delivered in slice 4

- Confirmed shared-failure-domain gaps hard-block recommendations; **`shared_failure_domain_hypothesis:`** gaps surface advisory only (`second_order_shared_failure_domain_hypothesis`).

## Delivered in slice 5

- Ready portfolio options set **`requiresHumanApprovalForSecondOrderRisk`** when material second-order gaps are present (hypothesis shared failure domain, concentration completeness/definite, confirmed shared failure).
- Compare **`advisoryGaps`** include **`second_order_human_approval_required`** when applicable.

## Delivered in slice 6

- When **`secondOrderBlocksRecommendation`** is true, **`lowerConcentrationReadyOptionIds`** lists up to four ready **resource/guardrail** options (by modeled coverage) for human review.
- Advisory gap **`second_order_lower_concentration_alternatives_considered`** when blocking gaps trigger alternative surfacing.

## Delivered in slice 7

- Portfolio compare binds **`secondOrderConcentrationContingencyDeltas`** from FND-148 graph-preview definite cases (gap fallback).
- **`lowerConcentrationReadyOptionIds`** ranks ready resource/guardrail options by fewer hotspot action overlaps when deltas are present.
- Advisory gap **`second_order_fnd148_contingency_delta_bound`** when deltas are attached.

## Delivered in slice 8

- Portfolio action→cloud resource binding index per `linkedLayerOptionId`.
- When layer options bind **different** resources and FND-148 contingency deltas exist, **`perOptionConcentrationContingencySimulations`** re-matches global deltas against each option's operational graph touch set.
- Advisory gap **`second_order_per_option_contingency_simulated`** when distinct per-option simulations are attached.
- Evidence gap **`portfolio_option_graph_resources_unmapped`** when an option's resources do not resolve to graph nodes.

## Delivered in slice 9

- Induced operational subgraph per layer option (bound resources + one-hop graph touch, capped at 64 nodes).
- Full **`EvaluateConcentrationGaps`** FND-148 preview on each scoped subgraph when bindings diverge; compare exposes **`perOptionConcentrationGraphPreviews`** with per-option `concentrationAdvisoryGaps`.
- Advisory gap **`second_order_per_option_concentration_preview_rerun`** when distinct scoped previews attach.

## Delivered in slice 10

- `POST …/portfolio-compare/offline-export?releaseSha=` returns canonical **`fnd149-portfolio-compare-per-option-export`** JSON (per-option contingency simulations and graph previews, advisory gaps).
- `scripts/assurance/fnd149-portfolio-compare-offline-export/` stdin CLI maps saved compare responses to the same envelope (`test_fnd149_portfolio_compare_offline_export.py`).

## Delivered in slice 11

- Owner-authorized run export annex: set **`ArchLucid:Assurance:RunExport:AllowFnd149PortfolioCompareOfflineExport`** and call run ZIP export (sync download or blob push) with **`includeFnd149PortfolioCompareOfflineExport=true`** and **`releaseSha`** to embed **`assurance/fnd149-portfolio-compare-per-option-export.json`** (canonical offline export built from advisory suggested bindings + portfolio compare with recorded concentration preview).
- Blob push outbox persists **`IncludeFnd149PortfolioCompareOfflineExport`**; worker dead-letters when annex was queued but owner config is off at process time (mirrors FND-147).

## Delivered in slice 12

- `scripts/assurance/validate_fnd149_portfolio_compare_export.py validate-export` pins canonical **`fnd149-portfolio-compare-per-option-export`** JSON (schema, per-option slice shape, advisory gap parity for `second_order_per_option_contingency_simulated` / `second_order_per_option_concentration_preview_rerun`).
- Application mapper test invokes Python `validate-export` on canonical bytes (mirrors FND-147 / FND-150 export harness wiring).

## Delivered in slice 13

- Run export annex regressions: `RunExportPackageBuilderTests` (FND-149 JSON wired into packaging), sync `DownloadRunExport` 400/authorized annex tests, blob-push processor dead-letter when FND-149 annex queued but owner config off.

## Next slices (ordered)

1. (none listed).