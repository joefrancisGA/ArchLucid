#!/usr/bin/env python3
"""Drift guard — score lift round 175 (semantic band and secondary export honesty)."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
REQUIRED_PATHS = [
    "archlucid-ui/src/lib/architecture/compare-semantic-support-band-nonzero-one-unsealed-not-load-failure-copy.ts",
    "archlucid-ui/src/lib/score-lift-round175-semantic-exports-batch-honesty.test.ts",
    "archlucid-ui/src/lib/score-lift-round175-semantic-exports-mounted-contract.test.ts",
]
PRIOR = "scripts/ci/assert-score-lift-round174-batch.py"


def main() -> int:
    missing = [r for r in REQUIRED_PATHS if not (REPO_ROOT / r).is_file()]
    if missing:
        print("Score lift round 175 drift — missing files:", file=sys.stderr)
        for item in missing:
            print(f"  - {item}", file=sys.stderr)
        return 1
    prior = REPO_ROOT / PRIOR
    if prior.is_file():
        completed = subprocess.run([sys.executable, str(prior)], cwd=REPO_ROOT)
        if completed.returncode != 0:
            return completed.returncode
    errors: list[str] = []
    panel = (
        REPO_ROOT
        / "archlucid-ui/src/app/(operator)/insights/compare-two-reviews/_sections/CompareSemanticSupportBandDeltaPanel.tsx"
    ).read_text(encoding="utf-8")
    if 'data-testid="compare-semantic-support-band-nonzero-one-unsealed-not-load-failure"' not in panel:
        errors.append("Semantic support band panel must mount non-zero unsealed honesty")
    chrome = (
        REPO_ROOT
        / "archlucid-ui/src/app/(operator)/insights/compare-two-reviews/_sections/CompareResultsPanelVerdictChrome.tsx"
    ).read_text(encoding="utf-8")
    if "showNonZeroCountsUnsealedHonesty" not in chrome:
        errors.append("Compare verdict chrome must pass non-zero unsealed honesty into semantic band panel")
    exports = (
        REPO_ROOT
        / "archlucid-ui/src/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailArtifactsExportsSection.tsx"
    ).read_text(encoding="utf-8")
    if 'data-testid="run-detail-deliverables-secondary-exports-finalize-when-unsealed"' not in exports:
        errors.append("Deliverables must mount secondary export finalize line when package unsealed")
    if errors:
        for item in errors:
            print(item, file=sys.stderr)
        return 1
    print("Score lift round 175 batch modules present.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
