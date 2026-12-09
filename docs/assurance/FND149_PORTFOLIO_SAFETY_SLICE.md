# FND-149 — portfolio safety gating (engineering slice 1)

**Status:** In progress (2026-12-09). **Backlog:** `ACTIVE_TECHNICAL_BACKLOG.md` **FND-149**.

## Delivered in slice 1

- Portfolio compare sets `secondOrderBlocksRecommendation` and withholds `bestReadyOptionId` when `secondOrderAdvisoryGaps` include `shared_failure_domain:*` (FND-147 pairs).

## Explicitly not claimed

- Introduced attack-path or privilege concentration in the Pareto objective.
- Automatic compensating-control recommendations.

## Next slices (ordered)

1. Fold concentration preview outcomes into compare when contingencies are supplied.
2. Human-approval requirement flags on layered options with material second-order risk.