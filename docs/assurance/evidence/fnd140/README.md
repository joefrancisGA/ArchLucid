# FND-140 committed evidence

Each subdirectory is named by the **release SHA** that produced the four product receipts.

| Field | Meaning |
| --- | --- |
| `manifest.json` | Pins `receiptSha256` per product/mode; `oracleCompareStatus` from harness `compare` |
| `comparison.json` | Full harness compare report |
| `receipts/*.json` | Canonical receipt bytes at record time |
| `promotionAuthorized` | Always `false` in engineering records until owner promotion |

**Refresh after receipt-evaluator changes:**

```sh
export PATH="$HOME/.dotnet:$PATH"
python3 scripts/assurance/record_fnd140_evidence.py
```

CI smokes (`test_fnd140_committed_evidence`, `test_fnd140_evidence_smoke`) replay an evidence manifest selected by the test harness; selection should be treated as an implementation detail (do not rely on filesystem mtimes). Older folders may be kept for history; remove only when owner confirms they are obsolete. To avoid ambiguity, keep only one evidence directory when refreshing unless you intentionally need multiple for history.