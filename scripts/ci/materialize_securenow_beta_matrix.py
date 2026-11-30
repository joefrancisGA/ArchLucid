#!/usr/bin/env python3
"""Materialize docs/securenow/BETA_EVIDENCE_MATRIX.json from beta_requirements_test_catalog.json."""
from __future__ import annotations
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CATALOG = ROOT / "docs/securenow/beta_requirements_test_catalog.json"
MATRIX = ROOT / "docs/securenow/BETA_EVIDENCE_MATRIX.json"


def main() -> int:
    catalog = json.loads(CATALOG.read_text(encoding="utf-8"))
    existing = json.loads(MATRIX.read_text(encoding="utf-8")) if MATRIX.is_file() else {"requirements": []}
    by_id = {row["id"]: row for row in existing.get("requirements", []) if isinstance(row, dict)}
    requirements = []
    for row in catalog.get("rows", []):
        rid = row["id"]
        base = by_id.get(rid, {"status": "UNKNOWN", "evidence": "No specific test execution evidence independently verified for this requirement."})
        merged = {**row, **base, **row}
        merged["id"] = rid
        requirements.append(merged)
    payload = {
        "schema_version": 2,
        "product": "SecureNow",
        "reference": "docs/securenow/SECURENOW_REQUIREMENTS.md",
        "purpose": "Evidence coverage, not automatic release authorization",
        "tracking_issues": ["5367"],
        "requirements": requirements,
    }
    MATRIX.write_text(json.dumps(payload, indent=2) + "\n", encoding="utf-8")
    print(f"Wrote {MATRIX} ({len(requirements)} requirements)")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
