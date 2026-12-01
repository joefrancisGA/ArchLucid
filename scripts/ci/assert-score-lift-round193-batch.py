#!/usr/bin/env python3
"""Drift guard — score lift round 193 (manifest detail bundle blocked prerequisite)."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
REQUIRED_PATHS = [
    "archlucid-ui/src/lib/score-lift-round193-manifest-detail-bundle-prerequisite-batch-honesty.test.ts",
    "archlucid-ui/src/lib/score-lift-round193-manifest-detail-bundle-prerequisite-mounted-contract.test.ts",
]
PRIOR = "scripts/ci/assert-score-lift-round192-batch.py"
BUTTON = REPO_ROOT / "archlucid-ui/src/components/ManifestDetailBundleExportButton.tsx"


def main() -> int:
    missing = [item for item in REQUIRED_PATHS if not (REPO_ROOT / item).is_file()]
    if missing:
        print("Score lift round 193 drift — missing files:", file=sys.stderr)
        for item in missing:
            print(f"  - {item}", file=sys.stderr)
        return 1
    prior = REPO_ROOT / PRIOR
    if prior.is_file():
        completed = subprocess.run([sys.executable, str(prior)], cwd=REPO_ROOT)
        if completed.returncode != 0:
            return completed.returncode
    if not BUTTON.is_file():
        print("ManifestDetailBundleExportButton.tsx is missing", file=sys.stderr)
        return 1
    text = BUTTON.read_text(encoding="utf-8")
    if 'testIdSuffix="manifest-detail-bundle"' not in text:
        print("ManifestDetailBundleExportButton must mount manifest-detail-bundle prerequisite", file=sys.stderr)
        return 1
    print("Score lift round 193 batch modules present.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
