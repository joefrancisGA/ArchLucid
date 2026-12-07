#!/usr/bin/env python3
"""Summarize pinned FND-179 labeled dedup-proposal cohort reports (offline).

Keeps Findings:EvidenceBoundDeduplicationPreview disabled. Owner-labeled
cohorts must set status to \"authorized\" before any rollout threshold decision.
"""

from __future__ import annotations

import argparse
import hashlib
import json
import sys
from pathlib import Path


REQUIRED_MANIFEST_FIELDS = ("schemaVersion", "status", "baseline", "proposalEngine", "cohorts")
REQUIRED_COHORT_FIELDS = ("cohortId", "reportSha256")
REQUIRED_REPORT_FIELDS = (
    "cohortId",
    "usefulReviewsCaught",
    "noisyReferrals",
    "missedUsefulReviews",
    "baselineOnlyMatches",
)
BASELINE = "deterministic-v1-dedupe"
PROPOSAL_ENGINE = "read-only-preview"


def digest(obj: object) -> str:
    payload = json.dumps(obj, sort_keys=True, separators=(",", ":"), ensure_ascii=True)
    return hashlib.sha256(payload.encode("utf-8")).hexdigest()


def require(condition: bool, message: str) -> None:
    if not condition:
        raise SystemExit(f"fnd179: {message}")


def load_json(path: Path) -> object:
    return json.loads(path.read_text(encoding="utf-8"))


def validate_manifest(manifest: dict) -> dict[str, dict]:
    for field in REQUIRED_MANIFEST_FIELDS:
        require(field in manifest, f"manifest missing '{field}'")

    require(manifest["schemaVersion"] == "fnd179-cohort/v1", "unsupported schemaVersion")
    require(manifest["status"] in {"template", "authorized"}, "status must be template or authorized")
    require(manifest["baseline"] == BASELINE, "baseline must remain deterministic-v1-dedupe")
    require(manifest["proposalEngine"] == PROPOSAL_ENGINE, "proposalEngine must remain read-only-preview")
    require(isinstance(manifest["cohorts"], list), "cohorts must be a list")

    by_id: dict[str, dict] = {}
    for row in manifest["cohorts"]:
        require(isinstance(row, dict), "cohort row must be an object")
        for field in REQUIRED_COHORT_FIELDS:
            require(field in row, f"cohort missing '{field}'")

        cohort_id = str(row["cohortId"]).strip()
        require(bool(cohort_id), "cohortId must be non-empty")
        require(cohort_id not in by_id, f"duplicate cohortId '{cohort_id}'")
        require(isinstance(row["reportSha256"], str) and len(row["reportSha256"]) == 64, "reportSha256 must be 64 hex")
        by_id[cohort_id] = row

    if manifest["status"] == "authorized":
        require(bool(by_id), "authorized status requires at least one cohort")

    return by_id


def validate_report(report: dict, expected_cohort_id: str) -> dict[str, int]:
    for field in REQUIRED_REPORT_FIELDS:
        require(field in report, f"report missing '{field}'")

    require(report["cohortId"] == expected_cohort_id, "report cohortId mismatch")
    metrics = {}
    for field in REQUIRED_REPORT_FIELDS[1:]:
        value = report[field]
        require(isinstance(value, int) and value >= 0, f"{field} must be >= 0")
        metrics[field] = value

    return metrics


def summarize(manifest: dict, reports: list[dict]) -> dict:
    cohorts = validate_manifest(manifest)
    totals = {
        "cohortCount": len(cohorts),
        "usefulReviewsCaught": 0,
        "noisyReferrals": 0,
        "missedUsefulReviews": 0,
        "baselineOnlyMatches": 0,
    }
    seen: set[str] = set()

    for report in reports:
        require(isinstance(report, dict), "each report must be an object")
        cohort_id = str(report.get("cohortId", "")).strip()
        require(cohort_id in cohorts, f"unexpected report cohortId '{cohort_id}'")
        require(cohort_id not in seen, f"duplicate report for '{cohort_id}'")
        seen.add(cohort_id)

        metrics = validate_report(report, cohort_id)
        require(digest(report) == cohorts[cohort_id]["reportSha256"], f"report digest mismatch for '{cohort_id}'")

        for key, value in metrics.items():
            totals[key] += value

    require(seen == set(cohorts), "missing report for one or more pinned cohorts")
    return {
        "schemaVersion": "fnd179-summary/v1",
        "status": manifest["status"],
        "baseline": manifest["baseline"],
        "proposalEngine": manifest["proposalEngine"],
        "totals": totals,
    }


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--manifest", type=Path, required=True)
    parser.add_argument(
        "--report",
        type=Path,
        action="append",
        default=[],
        help="Pinned labeled-cohort report JSON (repeatable). Omit when cohorts is empty.",
    )
    args = parser.parse_args(argv)

    manifest = load_json(args.manifest)
    require(isinstance(manifest, dict), "manifest must be an object")
    reports = [load_json(path) for path in args.report]
    summary = summarize(manifest, reports)
    json.dump(summary, sys.stdout, indent=2, sort_keys=True)
    sys.stdout.write("\n")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
