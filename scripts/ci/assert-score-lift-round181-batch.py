#!/usr/bin/env python3
"""Drift guard — score lift round 181 (picker seal badges and provenance unsealed discipline)."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
REQUIRED_PATHS = [
    "archlucid-ui/src/lib/architecture/compare-run-picker-seal-status-sealed-badge-copy.ts",
    "archlucid-ui/src/lib/architecture/compare-provenance-delta-nonzero-one-unsealed-not-load-failure-copy.ts",
    "archlucid-ui/src/lib/score-lift-round181-picker-provenance-batch-honesty.test.ts",
    "archlucid-ui/src/lib/score-lift-round181-picker-provenance-mounted-contract.test.ts",
]
PRIOR = "scripts/ci/assert-score-lift-round180-batch.py"


def main() -> int:
    missing = [r for r in REQUIRED_PATHS if not (REPO_ROOT / r).is_file()]
    if missing:
        print("Score lift round 181 drift — missing files:", file=sys.stderr)
        for item in missing:
            print(f"  - {item}", file=sys.stderr)
        return 1
    prior = REPO_ROOT / PRIOR
    if prior.is_file():
        completed = subprocess.run([sys.executable, str(prior)], cwd=REPO_ROOT)
        if completed.returncode != 0:
            return completed.returncode
    errors: list[str] = []
    pickers = (REPO_ROOT / "archlucid-ui/src/app/(operator)/insights/compare-two-reviews/_sections/CompareRunPickersSection.tsx").read_text(encoding="utf-8")
    if "compare-run-picker-seal-status-badge-left" not in pickers:
        errors.append("CompareRunPickersSection must mount left seal status badge")
    provenance = (REPO_ROOT / "archlucid-ui/src/app/(operator)/insights/compare-two-reviews/_sections/CompareProvenanceDeltaBand.tsx").read_text(encoding="utf-8")
    if 'data-testid="compare-provenance-delta-nonzero-one-unsealed-not-load-failure"' not in provenance:
        errors.append("CompareProvenanceDeltaBand must mount provenance unsealed honesty")
    if errors:
        for item in errors:
            print(item, file=sys.stderr)
        return 1
    print("Score lift round 181 batch modules present.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
