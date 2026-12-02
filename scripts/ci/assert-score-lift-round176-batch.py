#!/usr/bin/env python3
"""Drift guard — score lift round 176 (classification and treatment band unsealed honesty)."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
REQUIRED_PATHS = [
    "archlucid-ui/src/lib/architecture/compare-classification-band-nonzero-one-unsealed-not-load-failure-copy.ts",
    "archlucid-ui/src/lib/architecture/compare-treatment-band-nonzero-one-unsealed-not-load-failure-copy.ts",
    "archlucid-ui/src/lib/score-lift-round176-band-unsealed-batch-honesty.test.ts",
    "archlucid-ui/src/lib/score-lift-round176-band-unsealed-mounted-contract.test.ts",
]
PRIOR = "scripts/ci/assert-score-lift-round175-batch.py"


def main() -> int:
    missing = [r for r in REQUIRED_PATHS if not (REPO_ROOT / r).is_file()]
    if missing:
        print("Score lift round 176 drift — missing files:", file=sys.stderr)
        for item in missing:
            print(f"  - {item}", file=sys.stderr)
        return 1
    prior = REPO_ROOT / PRIOR
    if prior.is_file():
        completed = subprocess.run([sys.executable, str(prior)], cwd=REPO_ROOT)
        if completed.returncode != 0:
            return completed.returncode
    errors: list[str] = []
    classification = (
        REPO_ROOT
        / "archlucid-ui/src/app/(operator)/insights/compare-two-reviews/_sections/CompareClassificationBandDeltaPanel.tsx"
    ).read_text(encoding="utf-8")
    treatment = (
        REPO_ROOT
        / "archlucid-ui/src/app/(operator)/insights/compare-two-reviews/_sections/CompareTreatmentBandDeltaPanel.tsx"
    ).read_text(encoding="utf-8")
    if 'data-testid="compare-classification-band-nonzero-one-unsealed-not-load-failure"' not in classification:
        errors.append("Classification band must mount non-zero unsealed honesty")
    if 'data-testid="compare-treatment-band-nonzero-one-unsealed-not-load-failure"' not in treatment:
        errors.append("Treatment band must mount non-zero unsealed honesty")
    chrome = (
        REPO_ROOT
        / "archlucid-ui/src/app/(operator)/insights/compare-two-reviews/_sections/CompareResultsPanelVerdictChrome.tsx"
    ).read_text(encoding="utf-8")
    if chrome.count("showNonZeroCountsUnsealedHonesty") < 3:
        errors.append("Verdict chrome must pass non-zero unsealed honesty to semantic, classification, and treatment bands")
    if errors:
        for item in errors:
            print(item, file=sys.stderr)
        return 1
    print("Score lift round 176 batch modules present.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
