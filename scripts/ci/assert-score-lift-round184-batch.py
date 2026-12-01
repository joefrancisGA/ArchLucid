#!/usr/bin/env python3
"""Drift guard — score lift round 184 (compare verdict chrome unsealed discipline)."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
REQUIRED_PATHS = [
    "archlucid-ui/src/lib/architecture/compare-verdict-summary-one-unsealed-not-load-failure-copy.ts",
    "archlucid-ui/src/lib/score-lift-round184-compare-verdict-chrome-batch-honesty.test.ts",
    "archlucid-ui/src/lib/score-lift-round184-compare-verdict-chrome-mounted-contract.test.ts",
]
PRIOR = "scripts/ci/assert-score-lift-round183-batch.py"


def main() -> int:
    missing = [r for r in REQUIRED_PATHS if not (REPO_ROOT / r).is_file()]
    if missing:
        print("Score lift round 184 drift — missing files:", file=sys.stderr)
        for item in missing:
            print(f"  - {item}", file=sys.stderr)
        return 1
    prior = REPO_ROOT / PRIOR
    if prior.is_file():
        completed = subprocess.run([sys.executable, str(prior)], cwd=REPO_ROOT)
        if completed.returncode != 0:
            return completed.returncode
    errors: list[str] = []
    verdict = (
        REPO_ROOT / "archlucid-ui/src/components/compare/CompareVerdictSummary.tsx"
    ).read_text(encoding="utf-8")
    chrome = (
        REPO_ROOT
        / "archlucid-ui/src/app/(operator)/insights/compare-two-reviews/_sections/CompareResultsPanelVerdictChrome.tsx"
    ).read_text(encoding="utf-8")
    quality = (
        REPO_ROOT
        / "archlucid-ui/src/app/(operator)/insights/compare-two-reviews/_sections/CompareQualityDeltaPanel.tsx"
    ).read_text(encoding="utf-8")
    if 'data-testid="compare-verdict-summary-one-unsealed-not-load-failure"' not in verdict:
        errors.append("CompareVerdictSummary must mount unsealed not-load-failure line")
    if "compareIncludesUnsealedReview" not in chrome.split("CompareVerdictSummary", 1)[-1]:
        errors.append("CompareResultsPanelVerdictChrome must pass compareIncludesUnsealedReview to verdict summary")
    if "!showZeroCountsUnsealedHonesty" not in quality:
        errors.append("CompareQualityDeltaPanel must gate pipeline mount for zero-counts unsealed path")
    if errors:
        for item in errors:
            print(item, file=sys.stderr)
        return 1
    print("Score lift round 184 batch modules present.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
