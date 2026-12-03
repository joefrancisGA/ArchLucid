#!/usr/bin/env python3
"""Score paired synthetic buyer tasks. No network, product promotion, or telemetry."""

import argparse
import json
from statistics import median

CASES = ("empty", "incomplete", "attached")
CONDITIONS = ("inventory", "securenow")
FLAGS = ("decisionCorrect", "evidenceCorrect", "unsupportedLiveClaim")


def score(rows):
    if not isinstance(rows, list):
        raise ValueError("observations must be a JSON array")
    by_reviewer = {}
    for row in rows:
        if not isinstance(row, dict) or set(row) != {"reviewer", "case", "condition", "seconds", *FLAGS}:
            raise ValueError("invalid observation fields")
        reviewer, case, condition, seconds = (row[key] for key in ("reviewer", "case", "condition", "seconds"))
        if (not isinstance(reviewer, str) or not reviewer.strip() or case not in CASES or condition not in CONDITIONS
                or type(seconds) not in (int, float) or not 0 < seconds <= 3600
                or not all(type(row[key]) is bool for key in FLAGS)):
            raise ValueError("invalid observation value")
        observations = by_reviewer.setdefault(reviewer, {})
        if (case, condition) in observations:
            raise ValueError("duplicate reviewer, case and condition")
        observations[case, condition] = row

    complete = [rows for rows in by_reviewer.values() if len(rows) == len(CASES) * len(CONDITIONS)]
    result = {"completeReviewers": len(complete), "incompleteReviewers": len(by_reviewer) - len(complete),
              "result": "descriptive" if complete else "insufficient", "cases": {}}
    if not complete:
        return result
    for case in CASES:
        case_result = {}
        for condition in CONDITIONS:
            arm = [rows[case, condition] for rows in complete]
            case_result[condition] = {key: sum(row[key] for row in arm) for key in FLAGS}
            case_result[condition]["groundedCorrect"] = sum(map(grounded, arm))
        comparisons = [rows[case, "inventory"]["seconds"] - rows[case, "securenow"]["seconds"]
                       for rows in complete if all(grounded(rows[case, c]) for c in CONDITIONS)]
        case_result.update(comparablePairs=len(comparisons), medianSecondsSaved=median(comparisons) if comparisons else None)
        result["cases"][case] = case_result
    return result


def grounded(row):
    return row["decisionCorrect"] and row["evidenceCorrect"] and not row["unsupportedLiveClaim"]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("observations", type=argparse.FileType(encoding="utf-8"))
    args = parser.parse_args()
    with args.observations as handle:
        try:
            result = score(json.load(handle))
        except ValueError as error:
            parser.error(str(error))
    print(json.dumps(result, indent=2))


if __name__ == "__main__":
    main()
