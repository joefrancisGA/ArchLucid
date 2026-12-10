# FND-145 — product receipt projection (engineering slice 1)

**Status:** In progress (2026-12-09). **Backlog:** `ACTIVE_TECHNICAL_BACKLOG.md` **FND-145**.

## Delivered in slice 1

- `GET …/reviews/{runId}/systemic-remediation-assurance-receipt` — ArchLucid receipt projection from FND-141–143 read models (`SystemicRemediationAssuranceReceiptBuilder`).
- Explicit `evidenceGaps` for missing durable checkpoints and SecureNow world parity.

## Explicitly not claimed

- Full `evaluate_systemic_remediation.py` compare against synthetic worlds without additional integration work.
- SecureNow product receipt generation from this endpoint.

## Delivered in slice 2

- Harness-shaped `worlds[]` payload (`architecture-run` world, `selected` / `coveredInstances` / `benefit` plan).
- `selected` prefers resolved portfolio action ids when pattern matches exist.

## Delivered in slice 3

- Synthetic baseline + optional `plan-approved` checkpoint (`SystemicRemediationAssuranceCheckpointBuilder`).

## Delivered in slice 4

- `at=2` runtime projection checkpoint from linked remediation instance `durableMilestone` data (`SystemicRemediationAssuranceReceiptQueryService`).
- `?product=SecureNow` receipt projection stub (explicit gap).

## Delivered in slice 5

- `SystemicRemediationAssuranceHarnessShapeValidator` + `GET …?harnessShapeValidation=true` wrapper response.

## Delivered in slice 6

- `GET …/systemic-remediation-assurance-receipt/harness-wire?suiteSha256=&releaseSha=` exports FND-145 compare input JSON (architecture-run scope; compare vs synthetic worlds expected to block).

## Delivered in slice 7

- `SystemicRemediationSyntheticReceiptEvaluator` — C# test producer from harness **request** JSON only (parity with `test_evaluate_systemic_remediation.project_candidate`).
- `scripts/assurance/fnd145-systemic-receipt/` stdin producer (`ArchLucidSystemicRemediationReceipt`) for offline `compare` wiring alongside Python producers.

## Delivered in slice 8

- `scripts/ci/tests/test_fnd145_product_receipt.py` — both product receipts via .NET CLI through harness `compare` (`fnd145-systemic-remediation.yml`).

## Delivered in slice 9

- `SystemicRemediationAssuranceSecureNowReceiptBuilder` — scope **`fnd145-securenow-inventory-projection`**, world **`securenow-inventory-evidence`**, attribution from correlated attack-path ids (not `architecture-run` ArchLucid projection).

## Delivered in slice 10

- SecureNow receipt attribution prefers **hop `cloudResourceId`** instance keys when attack-path bodies are loaded for the pinned inventory snapshot.

## Delivered in slice 11

- SecureNow attribution skips **path-id** fallback when hop bodies are loaded but hops lack **`cloudResourceId`**; emits `attack_path_hop_cloud_resource_id_missing`.

## Next slices (ordered)

1. Portfolio-compare / second-order parity for remaining FND-148 graph-preview knobs (if any).
2. ~~Wire .NET producer into harness `compare` CI~~ — `test_fnd145_product_receipt.py` builds ArchLucid/SecureNow receipts via `fnd145-systemic-receipt` and runs harness `compare`.