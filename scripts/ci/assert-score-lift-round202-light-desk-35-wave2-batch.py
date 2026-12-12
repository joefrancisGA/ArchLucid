#!/usr/bin/env python3
"""Drift guard — score lift round 202 (Dec 2026 light-desk wave 2 codable follow-ups)."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
PRIOR = REPO_ROOT / "scripts/ci/assert-score-lift-round201-light-desk-35-batch.py"
AUDIT = REPO_ROOT / "scripts/ci/assert-light-desk-35-wave2-suggestions-audit.py"
MANIFEST = REPO_ROOT / "docs/assessments/light-desk-35-wave2-codable-follow-ups.v1.json"
REQUIRED_TESTS = [
    "archlucid-ui/src/lib/score-lift-round202-light-desk-35-wave2-batch-honesty.test.ts",
    "archlucid-ui/src/lib/score-lift-round202-light-desk-35-wave2-mounted-contract.test.ts",
]


def main() -> int:
    missing = [rel for rel in REQUIRED_TESTS if not (REPO_ROOT / rel).is_file()]
    if missing:
        print("Score lift round 202 drift — missing files:", file=sys.stderr)
        for rel in missing:
            print(f"  - {rel}", file=sys.stderr)
        return 1
    if not MANIFEST.is_file():
        print("Score lift round 202 drift — missing light-desk wave2 manifest JSON", file=sys.stderr)
        return 1
    if PRIOR.is_file():
        completed = subprocess.run([sys.executable, str(PRIOR)], cwd=REPO_ROOT)
        if completed.returncode != 0:
            return completed.returncode
    completed = subprocess.run([sys.executable, str(AUDIT)], cwd=REPO_ROOT)
    if completed.returncode != 0:
        return completed.returncode
    print("Score lift round 202 light-desk wave2 batch modules present.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())