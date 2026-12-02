#!/usr/bin/env python3
"""Drift guard — score lift round 194 (compare export blocked prerequisite)."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
REQUIRED_PATHS = [
    "archlucid-ui/src/lib/score-lift-round194-compare-export-prerequisite-batch-honesty.test.ts",
    "archlucid-ui/src/lib/score-lift-round194-compare-export-prerequisite-mounted-contract.test.ts",
]
PRIOR = "scripts/ci/assert-score-lift-round193-batch.py"
STACK = (
    REPO_ROOT
    / "archlucid-ui/src/app/(operator)/insights/compare-two-reviews/_sections/CompareResultsPanelDiffStack.tsx"
)
SUFFIXES = ("compare-manifest-export", "compare-end-to-end-export")


def main() -> int:
    missing = [item for item in REQUIRED_PATHS if not (REPO_ROOT / item).is_file()]
    if missing:
        print("Score lift round 194 drift — missing files:", file=sys.stderr)
        for item in missing:
            print(f"  - {item}", file=sys.stderr)
        return 1
    prior = REPO_ROOT / PRIOR
    if prior.is_file():
        completed = subprocess.run([sys.executable, str(prior)], cwd=REPO_ROOT)
        if completed.returncode != 0:
            return completed.returncode

    if not STACK.is_file():
        stack_display = str(STACK.relative_to(REPO_ROOT)) if STACK.is_absolute() else str(STACK)
        print(
            "Score lift round 194 drift — missing CompareResultsPanelDiffStack TSX file:",
            file=sys.stderr,
        )
        print(f"  - {stack_display}", file=sys.stderr)
        return 1

    text = STACK.read_text(encoding="utf-8")
    for suffix in SUFFIXES:
        if f'testIdSuffix="{suffix}"' not in text:
            print(f"CompareResultsPanelDiffStack must mount {suffix!r}", file=sys.stderr)
            return 1
    print("Score lift round 194 batch modules present.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
