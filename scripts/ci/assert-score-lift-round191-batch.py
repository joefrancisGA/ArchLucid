#!/usr/bin/env python3
"""Drift guard — score lift round 191 (run-scoped audit blocked prerequisite)."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
REQUIRED_PATHS = [
    "archlucid-ui/src/lib/score-lift-round191-run-scoped-audit-prerequisite-batch-honesty.test.ts",
    "archlucid-ui/src/lib/score-lift-round191-run-scoped-audit-prerequisite-mounted-contract.test.ts",
]
PRIOR = "scripts/ci/assert-score-lift-round190-batch.py"
SOURCE = REPO_ROOT / "archlucid-ui/src/components/runs/RunScopedAuditExportButton.tsx"
SUFFIXES = ("run-scoped-audit-export", "run-scoped-audit-export-click")


def main() -> int:
    missing = [r for r in REQUIRED_PATHS if not (REPO_ROOT / r).is_file()]
    if missing:
        print("Score lift round 191 drift — missing files:", file=sys.stderr)
        for item in missing:
            print(f"  - {item}", file=sys.stderr)
        return 1
    prior = REPO_ROOT / PRIOR
    if prior.is_file():
        completed = subprocess.run([sys.executable, str(prior)], cwd=REPO_ROOT)
        if completed.returncode != 0:
            return completed.returncode
    if not SOURCE.is_file():
        print("RunScopedAuditExportButton.tsx is missing", file=sys.stderr)
        return 1
    text = SOURCE.read_text(encoding="utf-8")
    for suffix in SUFFIXES:
        if f'testIdSuffix="{suffix}"' not in text:
            print(f"RunScopedAuditExportButton must mount suffix {suffix!r}", file=sys.stderr)
            return 1
    print("Score lift round 191 batch modules present.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
