#!/usr/bin/env python3
"""Drift guard — score lift round 174 (deliverables and compare quality delta honesty)."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
REQUIRED_PATHS = [
    "archlucid-ui/src/lib/architecture/compare-quality-delta-nonzero-one-unsealed-not-load-failure-copy.ts",
    "archlucid-ui/src/lib/score-lift-round174-deliverables-compare-batch-honesty.test.ts",
    "archlucid-ui/src/lib/score-lift-round174-deliverables-compare-mounted-contract.test.ts",
]
PRIOR = "scripts/ci/assert-score-lift-round173-batch.py"


def main() -> int:
    missing = [r for r in REQUIRED_PATHS if not (REPO_ROOT / r).is_file()]
    if missing:
        print("Score lift round 174 drift — missing files:", file=sys.stderr)
        for item in missing:
            print(f"  - {item}", file=sys.stderr)
        return 1
    prior = REPO_ROOT / PRIOR
    if prior.is_file():
        completed = subprocess.run([sys.executable, str(prior)], cwd=REPO_ROOT)
        if completed.returncode != 0:
            return completed.returncode
    errors: list[str] = []
    exports = (
        REPO_ROOT
        / "archlucid-ui/src/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailArtifactsExportsSection.tsx"
    ).read_text(encoding="utf-8")
    if 'data-testid="run-detail-deliverables-primary-export-finalize-when-unsealed"' not in exports:
        errors.append("Deliverables must mount primary export finalize line when package unsealed")
    panel = (
        REPO_ROOT
        / "archlucid-ui/src/app/(operator)/insights/compare-two-reviews/_sections/CompareQualityDeltaPanel.tsx"
    ).read_text(encoding="utf-8")
    if 'data-testid="compare-quality-delta-nonzero-one-unsealed-not-load-failure"' not in panel:
        errors.append("Compare quality delta must mount non-zero unsealed not-load-failure line")
    if "CompareVerdictPipelineIncompleteHonesty" not in panel:
        errors.append("Compare quality delta must mount pipeline incomplete honesty")
    chrome = (
        REPO_ROOT
        / "archlucid-ui/src/app/(operator)/insights/compare-two-reviews/_sections/CompareResultsPanelVerdictChrome.tsx"
    ).read_text(encoding="utf-8")
    if "baselinePickedSummary={leftPickedSummary}" not in chrome or "CompareQualityDeltaPanel" not in chrome:
        errors.append("Compare verdict chrome must pass picked summaries into quality delta panel")
    if errors:
        for item in errors:
            print(item, file=sys.stderr)
        return 1
    print("Score lift round 174 batch modules present.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

