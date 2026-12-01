#!/usr/bin/env python3
"""Drift guard — score lift round 188 (consulting and advisory blocked prerequisite)."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
REQUIRED_PATHS = [
    "archlucid-ui/src/lib/score-lift-round188-consulting-advisory-prerequisite-batch-honesty.test.ts",
    "archlucid-ui/src/lib/score-lift-round188-consulting-advisory-prerequisite-mounted-contract.test.ts",
]
PRIOR = "scripts/ci/assert-score-lift-round187-batch.py"
MOUNTS = (
    ("archlucid-ui/src/components/ConsultingDocxExportButton.tsx", "consulting-docx"),
    ("archlucid-ui/src/components/ReviewBoardWhitelabelConsultingExportButton.tsx", "whitelabel-consulting"),
    ("archlucid-ui/src/components/ExportTerraformAdvisoryButton.tsx", "terraform-advisory"),
)


def main() -> int:
    missing = [r for r in REQUIRED_PATHS if not (REPO_ROOT / r).is_file()]
    if missing:
        print("Score lift round 188 drift — missing files:", file=sys.stderr)
        for item in missing:
            print(f"  - {item}", file=sys.stderr)
        return 1
    prior = REPO_ROOT / PRIOR
    if prior.is_file():
        completed = subprocess.run([sys.executable, str(prior)], cwd=REPO_ROOT)
        if completed.returncode != 0:
            return completed.returncode
    for relative, suffix in MOUNTS:
        source = (REPO_ROOT / relative).read_text(encoding="utf-8")
        if f'testIdSuffix="{suffix}"' not in source:
            print(f"{relative} must mount prerequisite suffix {suffix!r}", file=sys.stderr)
            return 1
        if "runCollateralExportBlockedBecauseUnsealed" not in source:
            print(f"{relative} must gate the prerequisite on an unsealed manifest", file=sys.stderr)
            return 1
    print("Score lift round 188 batch modules present.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
