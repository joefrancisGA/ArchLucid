#!/usr/bin/env python3
"""Drift guard — score lift round 162 (SecureNow light-desk batch after round 161)."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
REQUIRED_PATHS = [
    "archlucid-ui/src/lib/score-lift-round162-batch-honesty.test.ts",
    "archlucid-ui/src/lib/score-lift-round162-wave-light-desk-mounted-contract.test.ts",
]
PRIOR = "scripts/ci/assert-score-lift-round161-batch.py"


def main() -> int:
    missing = [r for r in REQUIRED_PATHS if not (REPO_ROOT / r).is_file()]
    if missing:
        print("Score lift round 162 drift — missing files:", file=sys.stderr)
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
            "archlucid-ui/src/app/(operator)/administration/securenow-self-service/SecureNowSelfServicePageView.tsx",
            "securenow-self-service-cutting-edge-substrate",
            "Self-service must mount cutting-edge substrate",
        ),
        (
            "archlucid-ui/src/app/(operator)/integrations/cloud-connections/_sections/CloudConnectionsPageShell.tsx",
            "cloud-connections-cutting-edge-substrate",
            "Cloud connections must mount cutting-edge substrate",
        ),
        (
            "archlucid-ui/src/app/(operator)/insights/compare-two-reviews/_sections/CompareQualityDeltaPanel.tsx",
            "compare-quality-delta-sealed-review-buyer-path",
            "Compare quality delta must mount sealed-review buyer path",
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
    print("Score lift round 162 batch modules present.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())