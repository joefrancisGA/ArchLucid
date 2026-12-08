# FND-140 — engineering closeout (partial — backlog row remains open)

**Status:** Product receipt producer, CI oracle compare, committed evidence pins (`LATEST`), SQL writer→index handoff, SecureNow shared boundary, and regression harness are **engineering-delivered on `master`** (#10290, #10293, **#10310** merged). **Not** a backlog-row closeout until owner promotion, staging pipeline receipts, and FND-137 row removal gates pass. Preflight: `FND140_PREFLIGHT_GATES.md`.

## Verified engineering scope

| Area | Evidence |
| --- | --- |
| Independent harness | `scripts/assurance/evaluate_conditional_risk_acceptance.py`, pinned `tests/assurance/fnd140/waiver-worlds.json` |
| Product receipts (4) | `scripts/assurance/fnd140-conditional-receipt/`, FND-138/139 + FND-137 selector on incremental |
| CI | `.github/workflows/fnd140-conditional-risk-acceptance.yml`, `test_fnd140_product_receipt.py`, `test_fnd140_committed_evidence.py`, `test_fnd140_securenow_parity.py` |
| First product verification slice | `test_fnd140_first_verification_slice.py` (three-world doc table) |
| All-world checkpoint receipts | `test_fnd140_all_worlds_checkpoints.py` (seven worlds × full/incremental) |
| Full vs incremental parity | `test_fnd140_incremental_matches_full.py` |
| Local regression entry | `scripts/assurance/fnd140_regression.sh` |
| Committed evidence | `docs/assurance/evidence/fnd140/<releaseSha>/` + `LATEST` pointer via `record_fnd140_evidence.py` |
| Receipt test support | `scripts/ci/tests/fnd140_receipt_test_support.py` (TFM-agnostic DLL resolve, `sys.executable` harness) |
| Approval digest invariant | `test_fnd140_approval_digest_immutable.py` |
| FND-137 selector parity | `ConditionalRiskAcceptanceFnd140SurfaceTouchSelectionTests` |
| SQL handoff (FND-136→137) | `SqlFnd140WriterIndexHandoffTests`, `.github/workflows/fnd140-sql-pipeline.yml`, `FND140_SQL_PIPELINE_SLICE.md` |
| Waiver lifecycle compile check | `scripts/assurance/fnd140-waiver-lifecycle/` (scoped .NET primitives) |
| Promotion preflight doc | `FND140_PREFLIGHT_GATES.md`, `test_fnd140_preflight_gates_smoke.py` |

## Explicitly not closed (blocks backlog row removal)

| Item | Owner / dependency |
| --- | --- |
| `promotionAuthorized` true on harness compare | Owner promotion after staging receipts |
| Staging four receipts from **live** product entry (not offline FND-138/39 CLI) | Staging config + authorized scopes |
| Live suppression/dispatcher + SQL index on receipt path | FND-138/139 durable lifecycle |
| Dedicated SecureNow evaluator semantics | Product decision + new oracle pins |
| Remove **FND-137** / finalize **FND-140** backlog text | Owner sign-off on evidence scope |
| Staging promotion procedure | `FND140_STAGING_RECEIPT_CHECKLIST.md` (owner execution) |

## Recommended next engineering slices

1. **Owner-only:** staging receipt job and `promotionAuthorized` — not implementable without environment secrets and promotion decision.
2. Optional SQL-backed index hydration in receipt CLI — defer unless staging needs it; synthetic bindings remain the promotion path offline.
3. After material receipt-evaluator changes on `master`, run `record_fnd140_evidence.py` so `LATEST` matches the integrating `releaseSha`.

## Commands (local regression)

```bash
export PATH="$HOME/.dotnet:$PATH"
bash scripts/assurance/fnd140_regression.sh
bash scripts/assurance/generate_fnd140_product_receipts.sh
python3 scripts/assurance/record_fnd140_evidence.py
# Disposable SQL:
# dotnet test ArchLucid.Persistence.Tests/ArchLucid.Persistence.Tests.csproj -c Release \
#   --filter 'FullyQualifiedName~SqlFnd140WriterIndexHandoffTests'
```