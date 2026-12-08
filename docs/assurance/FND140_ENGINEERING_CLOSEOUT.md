# FND-140 — engineering closeout (closed — owner remainder on GTM)

**Status:** Product receipt producer, CI oracle compare, committed evidence pins, SQL writer→index handoff, SecureNow shared boundary, and regression harness are **engineering-delivered on `master`** ([#10290](https://github.com/joefrancisGA/ArchLucid/pull/10290), [#10293](https://github.com/joefrancisGA/ArchLucid/pull/10293), [#10310](https://github.com/joefrancisGA/ArchLucid/pull/10310)). Active tech backlog row **removed** (2026-12-08). Owner evidence acceptance, staging live receipts, and `promotionAuthorized` → **[G-ASSURANCE-46](../go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution)**. Spec: `FND140_CONDITIONAL_RISK_ACCEPTANCE.md`. Preflight: `FND140_PREFLIGHT_GATES.md`. Staging procedure: `FND140_STAGING_RECEIPT_CHECKLIST.md`.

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
| Receipt test support | `scripts/ci/tests/fnd140_receipt_test_support.py` |
| Approval digest invariant | `test_fnd140_approval_digest_immutable.py` |
| FND-137 selector parity | `ConditionalRiskAcceptanceFnd140SurfaceTouchSelectionTests` |
| SQL handoff (FND-136→137) | `SqlFnd140WriterIndexHandoffTests`, `.github/workflows/fnd140-sql-pipeline.yml`, `FND140_SQL_PIPELINE_SLICE.md` |
| Waiver lifecycle compile check | `scripts/assurance/fnd140-waiver-lifecycle/` |

## Owner remainder (not engineering backlog)

| Item | GTM / dependency |
| --- | --- |
| Accept offline evidence scope | **G-ASSURANCE-46** |
| Staging four receipts from **live** product entry | **G-ASSURANCE-46** |
| `promotionAuthorized` true after independent review | **G-ASSURANCE-46** |
| Live suppression/dispatcher on product path | **FND-138** / **FND-139** engineering |
| Dedicated SecureNow evaluator semantics | Product decision + new oracle pins |

## Commands (local regression)

```bash
export PATH="$HOME/.dotnet:$PATH"
bash scripts/assurance/fnd140_regression.sh
python3 scripts/assurance/record_fnd140_evidence.py
```