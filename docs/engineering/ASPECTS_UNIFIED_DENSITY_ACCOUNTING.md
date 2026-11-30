# Aspects unified defect-density accounting (#7789)

Run:

```bash
python3 scripts/aspects_unified_density_accounting.py
```

Outputs labeled populations:

- **historical_workbook_900_snapshot** — partial 900-first-parent workbook evidence (463 / 343,492 reviewed LOC at last pin).
- **github_review_ledger_subset** — narrow `aspects-review-ledger.jsonl` subset; never substitutes for workbook denominator.
- **historical_review_observations_total** — workbook observation count metadata from `aspects-historical-restoration-state.json`.

Do not publish a blended defects/KLOC rate across populations.
