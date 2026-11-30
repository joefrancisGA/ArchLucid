#!/usr/bin/env python3
"""Offline SecureNow beta hardening audit (#5367)."""
from __future__ import annotations
import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
REQUIRED_DOCS = (
    "docs/securenow/BETA_EVIDENCE_GATE.md",
    "docs/securenow/BETA_WITNESS_CHECKLIST.md",
    "docs/securenow/BETA_FIXTURE_SMOKE_ROUTE.md",
    "docs/securenow/BETA_HARDENING_AUDIT.md",
    "docs/securenow/beta_requirements_test_catalog.json",
)


def audit(root: Path) -> list[str]:
    errors: list[str] = []
    for rel in REQUIRED_DOCS:
        path = root / rel
        if not path.is_file():
            errors.append(f"missing {rel}")
    catalog_path = root / "docs/securenow/beta_requirements_test_catalog.json"
    matrix_path = root / "docs/securenow/BETA_EVIDENCE_MATRIX.json"
    try:
        catalog = json.loads(catalog_path.read_text(encoding="utf-8"))
        matrix = json.loads(matrix_path.read_text(encoding="utf-8"))
    except (OSError, ValueError) as exc:
        return [f"catalog/matrix unreadable: {exc}"]
    cat_ids = [row.get("id") for row in catalog.get("rows", []) if isinstance(row, dict)]
    mat_ids = [row.get("id") for row in matrix.get("requirements", []) if isinstance(row, dict)]
    if sorted(cat_ids) != sorted(mat_ids):
        errors.append("catalog ids and matrix ids differ")
    hardening = (root / "docs/securenow/BETA_HARDENING_AUDIT.md").read_text(encoding="utf-8")
    for token in ("VerificationFailed", "InsufficientEvidence", "AdvisoryGenerated", "ChangeImplemented"):
        if token not in hardening:
            errors.append(f"BETA_HARDENING_AUDIT.md missing vocabulary token {token}")
    return errors


def main() -> int:
    errors = audit(ROOT)
    if errors:
        for err in errors:
            print(err, file=sys.stderr)
        return 1
    print("SecureNow beta hardening audit: OK")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
