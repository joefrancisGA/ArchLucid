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

## Next slices (ordered)

1. Human-approval requirement flags on layered options with material second-order risk.
2. Hypothesis-only shared-failure-domain pairs withheld from hard blocks unless owner promotes.