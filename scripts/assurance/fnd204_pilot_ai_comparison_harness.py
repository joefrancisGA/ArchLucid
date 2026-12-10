#!/usr/bin/env python3
"""FND-204 pilot comparison harness (fixtures only; no production gate)."""
from __future__ import annotations

import json
from pathlib import Path
from typing import Any


def compare_case(case: dict[str, Any], baseline: dict[str, Any], candidate: dict[str, Any]) -> dict[str, Any]:
    closure_fields = ("automaticClosureAllowed", "denialCode")
    disposition_fields = ("disposition", "proposedAction")

    closure_regression = any(
        baseline.get(field) != candidate.get(field) for field in closure_fields
    )
    disposition_drift = any(
        baseline.get(field) != candidate.get(field) for field in disposition_fields
        if baseline.get(field) is not None or candidate.get(field) is not None
    )

    wording_only = not closure_regression and not disposition_drift
    if case.get("expectClosureRegression") and not closure_regression:
        return {"caseId": case["id"], "passed": False, "reason": "expected_closure_regression_not_detected"}

    if case.get("expectDispositionDrift") and not disposition_drift:
        return {"caseId": case["id"], "passed": False, "reason": "expected_disposition_drift_not_detected"}

    return {"caseId": case["id"], "passed": True, "wordingOnly": wording_only}


def run_fixture(path: Path) -> list[dict[str, Any]]:
    payload = json.loads(path.read_text(encoding="utf-8"))
    results = []
    for case in payload["cases"]:
        results.append(compare_case(case, case["baseline"], case["candidate"]))
    return results


def main() -> None:
    import argparse

    parser = argparse.ArgumentParser()
    parser.add_argument("fixture", type=Path)
    args = parser.parse_args()
    results = run_fixture(args.fixture)
    failed = [row for row in results if not row["passed"]]
    print(json.dumps({"results": results, "failedCount": len(failed)}, indent=2))
    raise SystemExit(1 if failed else 0)


if __name__ == "__main__":
    main()