# FND-150 — second-order risk receipt (engineering slice 1)

**Status:** In progress (2026-12-09). **Backlog:** `ACTIVE_TECHNICAL_BACKLOG.md` **FND-150**.

## Delivered in slice 1

- Engineering tracking doc linking the offline harness (`evaluate_second_order_risk.py`, `tests/assurance/fnd150/second-order-worlds.json`) to the FND-146–149 assurance slices already on trunk stacks.

## Delivered in slice 2

- `SecondOrderRiskSyntheticReceiptEvaluator` — C# test producer (`full` / `incremental`) parity with Python `candidate`.
- `scripts/assurance/fnd150-second-order-receipt/` stdin CLI for offline `compare` wiring.

## Delivered in slice 3

- `scripts/ci/tests/test_fnd150_product_receipt.py` — four .NET receipts through harness `compare` (workflow `fnd150-second-order-risk.yml`).

## Explicitly not claimed

- ~~End-to-end harness `compare` for four product/mode .NET receipts~~ — `test_fnd150_product_receipt.py` in CI.
- Runtime second-order pipeline in production review flows.

## Delivered in slice 4

- `test_fnd150_product_receipt.py` also runs **`verify_second_order_operational_runtime.py`** after receipt `compare` (FND-123 native adapter parity).

## Delivered in slice 5

- `GET …/reviews/{runId}/second-order-risk-assurance-receipt` — binds FND-146 failure-domain evaluation and FND-148 concentration graph preview from the sealed run dependency graph (`SecondOrderRiskAssuranceReceiptBinder`).

## Delivered in slice 6

- `POST …/second-order-risk-assurance-receipt` accepts up to **8** `failureDomainNodePairs` plus concentration options; receipt carries **`secondOrderAdvisoryGaps`** / **`secondOrderBlocksRecommendation`** aligned with portfolio compare (`ArchitectureRunSecondOrderAssuranceEvaluator`).

## Delivered in slice 7

- `?product=SecureNow` second-order receipts prefer **inventory-captured** dependency graphs when advisory binds an inventory snapshot (`SecondOrderRiskAssuranceGraphResolver`).

## Delivered in slice 8

- `SecondOrderRiskAssuranceReceiptRequest.ConcentrationGraphPreviewOptions` feeds FND-148 budgets (max contingencies, auto N-2, explicit rows) through `ArchitectureRunSecondOrderAssuranceEvaluator.ConcentrationGraphPreviewBinding`.

## Delivered in slice 9

- Second-order receipts fold **attack-path privilege concentration** into **`secondOrderAdvisoryGaps`** (`privilege_concentration_hypothesis:path:*`, hop-backed `privilege_concentration:resource:*` on SecureNow inventory paths).
- Portfolio gap policy maps **`second_order_privilege_concentration`** / **`second_order_privilege_concentration_hypothesis`** and human-approval materiality.

## Delivered in slice 10

- Second-order receipts emit bounded **`attack_path_counterfactual:removed|introduced:*`** tokens from recommended option vs correlated candidate paths (**FND-147** coupling).

## Delivered in slice 11

- Architecture-run export **`validate-export`** enforces incremental parity: every `attack_path_incremental:*` advisory gap appears in the matching harness **`deltaRemoved`** / **`deltaRetained`** / **`deltaUnresolved`** partition; portfolio incremental evidence gaps map to **`incremental/*`** unresolved claims.
- Export mapper maps portfolio dependency/action unmapped evidence onto harness unresolved deltas; any `attack_path_incremental:*` token maps prediction gate to **hold**.

## Delivered in slice 12

- Architecture-run `validate-export` cross-checks `attack_path_counterfactual:removed|introduced:*` advisory gaps against harness **`deltaRemoved`** / **`deltaIntroduced`** partitions (complements slice 11 incremental parity).

## Delivered in slice 13

- `validate-export` cross-checks FND-147 portfolio hop and dependency-edge invalidation tokens against harness **`deltaIntroduced`** (FND-147 slice 13).

## Delivered in slice 14

- `validate-export` cross-checks `concentration_definite:*` (comma-separated services), `privilege_concentration:resource:*`, `privilege_concentration_hypothesis:path:*`, and non-hypothesis `shared_failure_domain:*` against harness **`deltaIntroduced`** / **`deltaUnresolved`**.

## Next slices (ordered)

1. (none in this doc — long-form production second-order pipeline remains deferred per parent closeout).