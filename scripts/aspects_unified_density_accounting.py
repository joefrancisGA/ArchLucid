#!/usr/bin/env python3
"""Unified Aspects defect-density populations (#7789).

Never blends historical workbook denominators with the GitHub review ledger.
"""
from __future__ import annotations

import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
RESTORATION = ROOT / "docs/engineering/aspects-historical-restoration-state.json"
LEDGER = ROOT / "docs/engineering/aspects-review-ledger.jsonl"


def main() -> int:
    restoration = json.loads(RESTORATION.read_text(encoding="utf-8"))
    ledger_lines = [line for line in LEDGER.read_text(encoding="utf-8").splitlines() if line.strip()]
    ledger_rows = [json.loads(line) for line in ledger_lines]

    hist = restoration["last_900_first_parent_snapshot"]
    populations = {
        "historical_workbook_900_snapshot": {
            "label": "historical_workbook_partial_snapshot",
            "defects": hist["defects"],
            "unique_loc": hist["unique_loc"],
            "defects_per_kloc": hist["per_kloc"],
            "head_sha": hist["head_sha"],
            "status": "partial",
        },
        "github_review_ledger_subset": {
            "label": "current_master_narrow_subset",
            "observations": len(ledger_rows),
            "distinct_defect_ids": len({row.get("defect_id") for row in ledger_rows if row.get("defect_id")}),
            "unique_span_loc_reported": sum(
                int(row.get("reported_new_unique_loc") or 0) for row in ledger_rows if isinstance(row, dict)
            ),
            "status": "subset_only",
        },
        "historical_review_observations_total": restoration.get("historical_review_observations"),
    }
    populations["policy"] = restoration.get("published_rate_contract")
    print(json.dumps({"schema_version": 1, "tracking_issue": 7789, "populations": populations}, indent=2))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
