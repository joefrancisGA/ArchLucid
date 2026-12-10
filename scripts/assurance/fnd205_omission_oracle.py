#!/usr/bin/env python3
"""FND-205 silent omission oracle (pre-filter labels; evaluation only)."""
from __future__ import annotations

import json
from pathlib import Path
from typing import Any


def evaluate_snapshot(row: dict[str, Any], candidate_findings: list[str]) -> dict[str, Any]:
    expected = row["expectedOutcome"]
    published = set(candidate_findings)

    if expected == "positive_finding_required":
        omitted = [finding for finding in row.get("publishedFindings", []) if finding not in published]
        return {
            "snapshotId": row["snapshotId"],
            "omittedExpectedPositives": omitted,
            "silentOmission": len(omitted) > 0,
        }

    if expected == "verified_negative":
        false_positive = [finding for finding in published if finding not in row.get("publishedFindings", [])]
        return {
            "snapshotId": row["snapshotId"],
            "falsePositives": false_positive,
            "silentOmission": False,
        }

    if expected == "explicitly_inconclusive":
        return {
            "snapshotId": row["snapshotId"],
            "treatedAsVerifiedAbsence": len(published) == 0,
            "silentOmission": False,
        }

    return {"snapshotId": row["snapshotId"], "silentOmission": True, "reason": "unknown_label"}


def run_fixture(path: Path, candidate_by_snapshot: dict[str, list[str]]) -> dict[str, Any]:
    payload = json.loads(path.read_text(encoding="utf-8"))
    rows = [evaluate_snapshot(row, candidate_by_snapshot.get(row["snapshotId"], []))
            for row in payload["labeledSnapshots"]]

    control = payload["negativeControl"]
    hidden = control["suppressedFindingId"]
    candidate = candidate_by_snapshot.get(control["snapshotId"], [])
    negative_control_failed = hidden not in candidate and hidden not in control.get("publishedFindings", [])

    return {
        "rows": rows,
        "negativeControl": {
            "snapshotId": control["snapshotId"],
            "failed": negative_control_failed,
        },
        "failed": negative_control_failed or any(row.get("silentOmission") for row in rows),
    }


if __name__ == "__main__":
    import argparse

    parser = argparse.ArgumentParser()
    parser.add_argument("fixture", type=Path)
    parser.add_argument("--candidate-json", type=Path, required=True)
    args = parser.parse_args()
    candidate_map = json.loads(args.candidate_json.read_text(encoding="utf-8"))
    report = run_fixture(args.fixture, candidate_map)
    print(json.dumps(report, indent=2))
    raise SystemExit(1 if report["failed"] else 0)