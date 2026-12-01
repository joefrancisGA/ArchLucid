#!/usr/bin/env python3
"""Drift guard — score lift round 177 (ROI unsealed honesty and semantic pipeline discipline)."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
REQUIRED_PATHS = [
    "archlucid-ui/src/lib/architecture/compare-roi-headline-nonzero-estimates-one-unsealed-not-load-failure-copy.ts",
    "archlucid-ui/src/lib/score-lift-round177-roi-semantic-batch-honesty.test.ts",
    "archlucid-ui/src/lib/score-lift-round177-roi-semantic-mounted-contract.test.ts",
]
PRIOR = "scripts/ci/assert-score-lift-round176-batch.py"


def main() -> int:
    missing = [r for r in REQUIRED_PATHS if not (REPO_ROOT / r).is_file()]
    if missing:
        print("Score lift round 177 drift — missing files:", file=sys.stderr)
        for item in missing:
            print(f"  - {item}", file=sys.stderr)
        return 1
    prior = REPO_ROOT / PRIOR
    if prior.is_file():
        completed = subprocess.run([sys.executable, str(prior)], cwd=REPO_ROOT)
        if completed.returncode != 0:
            return completed.returncode
    errors: list[str] = []
    roi = (
        REPO_ROOT
        / "archlucid-ui/src/app/(operator)/insights/compare-two-reviews/_sections/CompareRoiHeadlineDeltaPanel.tsx"
    ).read_text(encoding="utf-8")
    if 'data-testid="compare-roi-headline-nonzero-estimates-one-unsealed-not-load-failure"' not in roi:
        errors.append("ROI headline panel must mount non-zero unsealed honesty")
    semantic = (
        REPO_ROOT
        / "archlucid-ui/src/app/(operator)/insights/compare-two-reviews/_sections/CompareSemanticSupportBandDeltaPanel.tsx"
    ).read_text(encoding="utf-8")
    if "CompareVerdictPipelineIncompleteHonesty" not in semantic:
        errors.append("Semantic support band must mount pipeline incomplete honesty")
    chrome = (
        REPO_ROOT
        / "archlucid-ui/src/app/(operator)/insights/compare-two-reviews/_sections/CompareResultsPanelVerdictChrome.tsx"
    ).read_text(encoding="utf-8")
    if "showNonZeroEstimatesUnsealedHonesty" not in chrome:
        errors.append("Verdict chrome must pass non-zero ROI unsealed honesty")
    if errors:
        for item in errors:
            print(item, file=sys.stderr)
        return 1
    print("Score lift round 177 batch modules present.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
