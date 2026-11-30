#!/usr/bin/env python3
"""Validate shared 16-dimension architecture quality scorecard (#5390)."""
from __future__ import annotations
import argparse
import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DEFAULT = ROOT / "config/engineering/shared_architecture_quality_scorecard.v1.json"
REQUIRED_DIM = 16


def validate(payload: object) -> list[str]:
    errors: list[str] = []
    if not isinstance(payload, dict):
        return ["scorecard must be a JSON object"]
    dims = payload.get("dimensions")
    if not isinstance(dims, list) or len(dims) != REQUIRED_DIM:
        errors.append(f"dimensions must contain exactly {REQUIRED_DIM} entries")
        return errors
    total = 0
    ids: set[str] = set()
    for index, item in enumerate(dims):
        if not isinstance(item, dict):
            errors.append(f"dimensions[{index}] must be an object")
            continue
        dim_id = item.get("id")
        if not isinstance(dim_id, str) or not dim_id.strip():
            errors.append(f"dimensions[{index}]: id required")
            continue
        if dim_id in ids:
            errors.append(f"duplicate dimension id {dim_id}")
        ids.add(dim_id)
        weight = item.get("weight")
        if not isinstance(weight, int) or weight <= 0:
            errors.append(f"{dim_id}: weight must be a positive integer")
        else:
            total += weight
        for field in ("evidence_command", "archlucid_lane", "securenow_lane", "status", "gap"):
            if not isinstance(item.get(field), str) or not str(item.get(field)).strip():
                errors.append(f"{dim_id}: missing {field}")
        status = item.get("status")
        if status not in {"UNKNOWN", "PASS", "FAIL", "BLOCKED"}:
            errors.append(f"{dim_id}: invalid status {status!r}")
        if status == "PASS":
            for field in ("result_reference", "commit_sha"):
                if not isinstance(item.get(field), str) or not str(item.get(field)).strip():
                    errors.append(f"{dim_id}: PASS requires {field}")
    if total != int(payload.get("weight_total", 0)):
        errors.append(f"weights must sum to weight_total ({payload.get('weight_total')}), got {total}")
    if payload.get("tracking_issue") != 5390:
        errors.append("tracking_issue must be 5390")
    return errors


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--scorecard", type=Path, default=DEFAULT)
    args = parser.parse_args(argv)
    try:
        payload = json.loads(args.scorecard.read_text(encoding="utf-8"))
    except (OSError, ValueError) as exc:
        print(f"scorecard unreadable: {exc}", file=sys.stderr)
        return 2
    errors = validate(payload)
    if errors:
        for err in errors:
            print(err, file=sys.stderr)
        print("shared architecture quality scorecard: FAILED", file=sys.stderr)
        return 1
    print("shared architecture quality scorecard: structurally valid; all dimensions UNKNOWN until observed")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
