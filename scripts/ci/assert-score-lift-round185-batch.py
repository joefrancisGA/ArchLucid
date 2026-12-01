#!/usr/bin/env python3
"""Drift guard — score lift round 185 (compare sponsor and insufficient discipline)."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
REQUIRED_PATHS = [
    "archlucid-ui/src/lib/architecture/compare-verdict-zero-changes-one-unsealed-not-load-failure-copy.ts",
    "archlucid-ui/src/lib/architecture/compare-sponsor-lens-one-unsealed-not-load-failure-copy.ts",
    "archlucid-ui/src/lib/architecture/compare-insufficient-finalized-pipeline-incomplete-not-load-failure-copy.ts",
    "archlucid-ui/src/lib/score-lift-round185-compare-sponsor-insufficient-batch-honesty.test.ts",
    "archlucid-ui/src/lib/score-lift-round185-compare-sponsor-insufficient-mounted-contract.test.ts",
]
PRIOR = "scripts/ci/assert-score-lift-round184-batch.py"


def main() -> int:
    missing = [r for r in REQUIRED_PATHS if not (REPO_ROOT / r).is_file()]
    if missing:
        print("Score lift round 185 drift — missing files:", file=sys.stderr)
        for item in missing:
            print(f"  - {item}", file=sys.stderr)
        return 1
    prior = REPO_ROOT / PRIOR
    if prior.is_file():
        completed = subprocess.run([sys.executable, str(prior)], cwd=REPO_ROOT)
        if completed.returncode != 0:
            return completed.returncode
    pickers = (
        REPO_ROOT
        / "archlucid-ui/src/app/(operator)/insights/compare-two-reviews/_sections/CompareRunPickersSection.tsx"
    ).read_text(encoding="utf-8")
    if "compare-run-picker-seal-status-badge-correlation-left" not in pickers:
        print("CompareRunPickersSection must mount correlation seal badges", file=sys.stderr)
        return 1
    print("Score lift round 185 batch modules present.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
