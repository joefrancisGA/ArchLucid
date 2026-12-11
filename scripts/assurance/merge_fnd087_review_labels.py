#!/usr/bin/env python3
"""Merge independent review labels into a pinned FND-087 cohort export (offline, read-only inputs)."""

from __future__ import annotations

import argparse
import hashlib
import json
import sys
from pathlib import Path
from typing import Any

SCHEMA_VERSION = 1
TOKEN = r"^[a-z][a-z0-9._-]{0,63}$"


def _require(condition: bool, message: str) -> None:
    if not condition:
        raise SystemExit(message)


def _load_json(path: Path) -> Any:
    try:
        return json.loads(path.read_text(encoding="utf-8"))
    except (OSError, json.JSONDecodeError) as error:
        raise SystemExit(f"Could not read JSON from {path}: {error}") from error


def _write_json(path: Path, document: Any) -> bytes:
    raw = json.dumps(document, indent=2, sort_keys=False).encode("utf-8") + b"\n"
    path.write_bytes(raw)
    return raw


def _validate_token(value: str, label: str) -> str:
    import re

    _require(isinstance(value, str) and re.fullmatch(TOKEN, value), f"{label}: invalid token")
    return value


def _parse_labels(document: Any) -> list[dict[str, Any]]:
    _require(isinstance(document, dict), "labels: root must be an object")
    _require(document.get("schemaVersion") == SCHEMA_VERSION, "labels: unsupported schemaVersion")
    rows = document.get("labels")
    _require(isinstance(rows, list) and rows, "labels: labels must be a nonempty array")
    seen: set[tuple[str | None, str]] = set()
    parsed: list[dict[str, Any]] = []
    for index, row in enumerate(rows):
        _require(isinstance(row, dict), f"labels[{index}]: must be an object")
        window_id = row.get("windowId")
        if window_id is not None:
            _validate_token(window_id, f"labels[{index}].windowId")
        case_id = _validate_token(row["caseId"], f"labels[{index}].caseId")
        key = (window_id, case_id)
        _require(key not in seen, f"labels: duplicate windowId/caseId pair {key}")
        seen.add(key)
        priority = row.get("reviewPriority")
        _require(isinstance(priority, bool), f"labels[{index}].reviewPriority must be true or false")
        parsed.append({**row, "windowId": window_id, "caseId": case_id, "reviewPriority": priority})
    return parsed


def _finding_lists(cohort: dict[str, Any]) -> list[tuple[str | None, list[dict[str, Any]]]]:
    targets: list[tuple[str | None, list[dict[str, Any]]]] = []
    for profile in cohort.get("profiles") or []:
        if isinstance(profile, dict) and isinstance(profile.get("findings"), list):
            targets.append((profile.get("id"), profile["findings"]))
    dual = cohort.get("dualWindowReplay")
    if isinstance(dual, dict):
        for window in dual.get("windows") or []:
            if isinstance(window, dict) and isinstance(window.get("findings"), list):
                targets.append((window.get("id"), window["findings"]))
    return targets


def _blinded_case_ids(report: dict[str, Any]) -> dict[str | None, set[str]]:
    blinded: dict[str | None, set[str]] = {}
    dual = report.get("dualWindowReplay")
    if not isinstance(dual, dict):
        return blinded
    for window in dual.get("windows") or []:
        if not isinstance(window, dict):
            continue
        window_id = window.get("id")
        review = window.get("blindedReview")
        if not isinstance(review, dict):
            continue
        packet = review.get("reviewerPacket")
        if not isinstance(packet, dict):
            continue
        cases = packet.get("cases")
        if not isinstance(cases, list):
            continue
        tokens: set[str] = set()
        for item in cases:
            if isinstance(item, dict) and isinstance(item.get("caseId"), str):
                tokens.add(item["caseId"])
        if tokens:
            blinded[window_id] = tokens
    return blinded


def _apply_label(finding: dict[str, Any], row: dict[str, Any]) -> None:
    finding["reviewPriority"] = row["reviewPriority"]
    for field in ("reachabilityDecisive", "reachability", "reachabilityEvidenceRef"):
        if field in row:
            finding[field] = row[field]


def merge_labels(
    cohort: dict[str, Any],
    labels: list[dict[str, Any]],
    *,
    report: dict[str, Any] | None = None,
    require_complete: bool = False,
    allow_extra: bool = False,
) -> tuple[dict[str, Any], list[str]]:
    _require(cohort.get("schemaVersion") == 1, "cohort: unsupported schemaVersion")
    targets = _finding_lists(cohort)
    _require(targets, "cohort: no profile or dual-window findings to update")

    blinded = _blinded_case_ids(report) if report else {}
    updated: list[str] = []
    by_window: dict[str | None, list[dict[str, Any]]] = {}
    for row in labels:
        by_window.setdefault(row["windowId"], []).append(row)

    for window_id, rows in by_window.items():
        if window_id is not None and blinded and window_id not in blinded:
            raise SystemExit(f"labels: windowId {window_id!r} not present in calibration report")
        for row in rows:
            case_id = row["caseId"]
            if blinded:
                scope = blinded.get(window_id)
                if scope is not None and case_id not in scope:
                    raise SystemExit(f"labels: caseId {case_id!r} is outside the blinded frame for {window_id!r}")
            matched = 0
            for target_window_id, findings in targets:
                if window_id is not None and target_window_id != window_id:
                    continue
                for finding in findings:
                    if isinstance(finding, dict) and finding.get("id") == case_id:
                        _apply_label(finding, row)
                        matched += 1
            if window_id is None and matched != 1:
                raise SystemExit(f"labels: caseId {case_id!r} must match exactly one finding (matched {matched})")
            if window_id is not None and matched != 1:
                raise SystemExit(
                    f"labels: caseId {case_id!r} in window {window_id!r} must match exactly one finding (matched {matched})")
            updated.append(case_id if window_id is None else f"{window_id}/{case_id}")

    if require_complete and blinded:
        labeled = {(row.get("windowId"), row["caseId"]) for row in labels}
        for window_id, tokens in blinded.items():
            for case_id in tokens:
                if (window_id, case_id) not in labeled:
                    raise SystemExit(f"labels: missing adjudication for {window_id}/{case_id}")

    if not allow_extra and blinded:
        allowed = {(window_id, case_id) for window_id, tokens in blinded.items() for case_id in tokens}
        for row in labels:
            key = (row.get("windowId"), row["caseId"])
            if key not in allowed:
                raise SystemExit(f"labels: unexpected case outside blinded frame: {key}")

    return cohort, sorted(updated)


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("cohort", type=Path, help="Pinned cohort JSON (unchanged on disk unless --output is set)")
    parser.add_argument("labels", type=Path, help="Adjudication bundle JSON (schemaVersion 1)")
    parser.add_argument("-o", "--output", type=Path, help="Write merged cohort here; default overwrites cohort path")
    parser.add_argument("--report", type=Path, help="Prior calibration CLI stdout JSON (validates blinded frame)")
    parser.add_argument(
        "--require-complete",
        action="store_true",
        help="Require a label for every blinded case listed in --report",
    )
    parser.add_argument(
        "--allow-extra",
        action="store_true",
        help="Allow labels for case ids not present in the blinded frame",
    )
    args = parser.parse_args(argv)

    cohort = _load_json(args.cohort)
    labels = _parse_labels(_load_json(args.labels))
    report = _load_json(args.report) if args.report else None
    if report is not None and "dualWindowReplay" not in report:
        raise SystemExit("report: expected dualWindowReplay section from the calibration CLI")

    merged, touched = merge_labels(
        cohort,
        labels,
        report=report,
        require_complete=args.require_complete,
        allow_extra=args.allow_extra,
    )
    destination = args.output or args.cohort
    raw = _write_json(destination, merged)
    digest = hashlib.sha256(raw).hexdigest()
    print(json.dumps({"cohortSha256": digest, "updatedCaseCount": len(touched), "updatedCases": touched}, indent=2))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())