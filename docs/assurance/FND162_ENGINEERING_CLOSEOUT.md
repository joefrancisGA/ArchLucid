# FND-162 engineering closeout — adaptive investigation product receipts

**Status:** Engineering **closed** for the delivered C# product receipt producer slice (2026-12-10). Offline oracle fixtures, Python compare, and pinned ArchLucid/SecureNow receipts are on `master`. Hosted worker orchestration and broader FND-158–161 surfaces are tracked separately ([FND-158–161 closeout](FND158_FND161_ENGINEERING_CLOSEOUT.md)).

## Shipped (this slice)

| Area | Evidence |
| --- | --- |
| Product receipt runner | `scripts/assurance/fnd162-budget-reservation/AdaptiveInvestigationReceiptRunner.cs` — stdin JSON request from `evaluate_adaptive_investigation.py`, fixture replay per world |
| CLI entry | `BudgetReservationAssurance.csproj` / `Program.cs` — `--product-receipt ArchLucid` or `--product-receipt SecureNow` with `FND162_SUITE` pointing at the reviewed worlds file |
| FND-158 wiring | `EvidenceAcquisitionInvestigationScheduler.PlanExecutionOrder` and `ReplanAfterCompletedProbe` drive probe order from candidates |
| FND-159 wiring | `ReviewWorkAdmission` / `ReviewWorkBudget` hold, settle, and critical-floor release through `EvidenceAcquisitionReviewWorkBridge` |
| Python compare | `scripts/assurance/evaluate_adaptive_investigation.py` `request` + `compare` against the independent scheduling oracle (six synthetic worlds, both products) |
| Pinned receipts | `scripts/assurance/regression-evidence/fnd162-product-receipts/ArchLucid-investigation-receipt.json`, `SecureNow-investigation-receipt.json` |
| Record script | `scripts/assurance/record_fnd162_product_receipts.sh` — rebuilds pins at `HEAD^{commit}` and re-runs receipt tests |
| CI / contract test | `scripts/ci/tests/test_fnd162_csharp_product_receipt.py`; also exercised in `.github/workflows/fnd158-161-adaptive-investigation.yml` |
| Assurance narrative | [FND-162 adaptive investigation assurance](FND162_ADAPTIVE_INVESTIGATION.md) — worlds table, digest rules, operator compare flow |

### Suite and digest pins

| Input | Path / value |
| --- | --- |
| Worlds fixture | `tests/assurance/fnd162/investigation-worlds.json` |
| Reviewed suite SHA-256 | `de567e4a01e027af75fe5f2dfc7c529a09bd69757474a3cbabb4b97624f5b9e9` (canonical JSON digest, not pretty-printed file bytes) |
| Receipt binding | Each receipt carries `suiteSha256`, `releaseSha`, `product`, and per-world `selected`, `used`, `decisions`, `decisionValue`, `unresolvedSeverity`, `escalations`, `stop`, `authority`, `provesOptimal` |

ArchLucid and SecureNow share the same runner; world scope keys come from the Python `request` payload (product fixture slots), not separate C# assemblies.

## Verification

Focused contract (required for this closeout):

```bash
export PATH="${HOME}/.dotnet:${PATH}"
python3 -m unittest discover -s scripts/ci/tests -p test_fnd162_csharp_product_receipt.py -v
```

Broader offline assurance (documented in the assurance guide; not extended by this closeout):

```bash
python3 -m unittest discover -s scripts/ci/tests -p test_evaluate_adaptive_investigation.py -v
dotnet run -c Release --project scripts/assurance/fnd162-budget-reservation/BudgetReservationAssurance.csproj
```

Refresh pinned product receipts only when intentionally rebinding to a new integration SHA:

```bash
bash scripts/assurance/record_fnd162_product_receipts.sh
```

## Out of scope (owner / long-form intent)

- **FND-158–161 expansion:** No new scheduler, admission, severity-honesty, or analytical-adequacy behavior in this closeout; see [FND-158–161 engineering closeout](FND158_FND161_ENGINEERING_CLOSEOUT.md).
- **Hosted multi-resource worker orchestration** beyond the assurance harness (tokens/compute metering in production hosts, live probes, promotion authority).
- **UI/API surfacing** of `ExposureSeverityHonesty` on all finding and export paths.
- **FND-151–156** attacker-state work, **FND-156** symbolic receipts, and **FND-197** (separate backlog / assurance rows).
- **Oracle semantics:** `evaluate_adaptive_investigation.py` behavior unchanged; the source-linked `compare_review_work_to_oracle.py` adapter still models only API calls and worker time, not the fixture's full four-resource policy—value-optimal shared-check scheduling is asserted via C# product receipt compare, not that two-resource replay.

Advisory passes from this suite cannot authorize promotion, assert live product parity, or replace customer evidence. Commercial execution of dependent assurance programs remains in the [GTM backlog](../go-to-market/GTM_BACKLOG.md) where applicable.