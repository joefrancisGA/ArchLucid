#!/usr/bin/env python3
"""Drift guard — score lift round 163 (SecureNow light-desk batch after round 162)."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
REQUIRED_PATHS = [
    "archlucid-ui/src/lib/score-lift-round163-batch-honesty.test.ts",
    "archlucid-ui/src/lib/score-lift-round163-wave-light-desk-mounted-contract.test.ts",
]
PRIOR = "scripts/ci/assert-score-lift-round162-batch.py"


def main() -> int:
    missing = [r for r in REQUIRED_PATHS if not (REPO_ROOT / r).is_file()]
    if missing:
        print("Score lift round 163 drift — missing files:", file=sys.stderr)
        for item in missing:
            print(f"  - {item}", file=sys.stderr)
        return 1
    prior = REPO_ROOT / PRIOR
    if prior.is_file():
        completed = subprocess.run([sys.executable, str(prior)], cwd=REPO_ROOT)
        if completed.returncode != 0:
            return completed.returncode
    errors: list[str] = []
    checks: list[tuple[str, str, str]] = [
        (
            "archlucid-ui/src/app/(operator)/administration/securenow-quote-packet/SecureNowQuotePacketPageView.tsx",
            "securenow-quote-packet-cutting-edge-substrate",
            "Quote packet must mount cutting-edge substrate",
        ),
        (
            "archlucid-ui/src/app/(operator)/integrations/cloud-connections/_sections/CloudConnectionsPageShell.tsx",
            "cloud-connections-agent-readiness-substrate",
            "Cloud connections must mount agent readiness substrate",
        ),
        (
            "archlucid-ui/src/app/(operator)/insights/compare-two-reviews/_sections/CompareGovernanceDiffEmptyPartialHonesty.tsx",
            "compare-governance-diff-empty-sealed-review-buyer-path",
            "Compare governance diff empty honesty must mount sealed-review buyer path",
        ),
    ]
    for relative_path, needle, message in checks:
        path = REPO_ROOT / relative_path
        if needle not in path.read_text(encoding="utf-8"):
            errors.append(message)
    if errors:
        for item in errors:
            print(item, file=sys.stderr)
        return 1
    print("Score lift round 163 batch modules present.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
