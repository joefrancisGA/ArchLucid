#!/usr/bin/env python3
"""Drift guard — score lift round 196 (package print body blocked prerequisite)."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
REQUIRED_PATHS = [
    "archlucid-ui/src/lib/score-lift-round196-package-print-body-prerequisite-batch-honesty.test.ts",
    "archlucid-ui/src/lib/score-lift-round196-package-print-body-prerequisite-mounted-contract.test.ts",
]
PRIOR = "scripts/ci/assert-score-lift-round195-batch.py"
VIEW = (
    REPO_ROOT
    / "archlucid-ui/src/app/(operator)/architecture/reviews/[reviewId]/print/_sections/PackagePrintPageView.tsx"
)
SUFFIXES = ("package-print-body", "package-print-meeting-capture")


def main() -> int:
    missing = [item for item in REQUIRED_PATHS if not (REPO_ROOT / item).is_file()]
    if missing:
        print("Score lift round 196 drift — missing files:", file=sys.stderr)
        for item in missing:
            print(f"  - {item}", file=sys.stderr)
        return 1
    prior = REPO_ROOT / PRIOR
    if prior.is_file():
        completed = subprocess.run([sys.executable, str(prior)], cwd=REPO_ROOT)
        if completed.returncode != 0:
            return completed.returncode
    if not VIEW.is_file():
        print("Score lift round 196 drift — missing PackagePrintPageView.tsx", file=sys.stderr)
        return 1
    text = VIEW.read_text(encoding="utf-8")
    for suffix in SUFFIXES:
        if f'testIdSuffix="{suffix}"' not in text:
            print(f"PackagePrintPageView must mount {suffix!r}", file=sys.stderr)
            return 1
    if "package-print-body-unsealed-honesty" not in text:
        print("PackagePrintPageView must mount package-print-body-unsealed-honesty", file=sys.stderr)
        return 1
    print("Score lift round 196 batch modules present.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
