#!/usr/bin/env python3
"""Drift guard — score lift round 189 (golden manifest blocked prerequisite)."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
REQUIRED_PATHS = [
    "archlucid-ui/src/lib/score-lift-round189-golden-manifest-prerequisite-batch-honesty.test.ts",
    "archlucid-ui/src/lib/score-lift-round189-golden-manifest-prerequisite-mounted-contract.test.ts",
]
PRIOR = "scripts/ci/assert-score-lift-round188-batch.py"
SUFFIXES = ("golden-manifest-primary", "golden-manifest-more-formats")


def main() -> int:
    missing = [r for r in REQUIRED_PATHS if not (REPO_ROOT / r).is_file()]
    if missing:
        print("Score lift round 189 drift — missing files:", file=sys.stderr)
        for item in missing:
            print(f"  - {item}", file=sys.stderr)
        return 1
    prior = REPO_ROOT / PRIOR
    if prior.is_file():
        completed = subprocess.run([sys.executable, str(prior)], cwd=REPO_ROOT)
        if completed.returncode != 0:
            return completed.returncode
    golden = (REPO_ROOT / "archlucid-ui/src/components/GoldenManifestExportMenu.tsx").read_text(
        encoding="utf-8",
    )
    for suffix in SUFFIXES:
        if f'testIdSuffix="{suffix}"' not in golden:
            print(f"GoldenManifestExportMenu must mount prerequisite suffix {suffix!r}", file=sys.stderr)
            return 1
    if "packageSealed={packageSealedForGoldenExport}" not in golden:
        print("GoldenManifestExportMenu must pass packageSealedForGoldenExport", file=sys.stderr)
        return 1
    print("Score lift round 189 batch modules present.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
