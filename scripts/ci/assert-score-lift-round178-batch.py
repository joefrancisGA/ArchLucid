#!/usr/bin/env python3
"""Drift guard — score lift round 178 (gate unsealed honesty and band pipeline discipline)."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
REQUIRED_PATHS = [
    "archlucid-ui/src/lib/architecture/compare-gate-outcome-nonzero-one-unsealed-not-load-failure-copy.ts",
    "archlucid-ui/src/lib/score-lift-round178-gate-pipeline-batch-honesty.test.ts",
    "archlucid-ui/src/lib/score-lift-round178-gate-pipeline-mounted-contract.test.ts",
]
PRIOR = "scripts/ci/assert-score-lift-round177-batch.py"


def main() -> int:
    missing = [r for r in REQUIRED_PATHS if not (REPO_ROOT / r).is_file()]
    if missing:
        print("Score lift round 178 drift — missing files:", file=sys.stderr)
        for item in missing:
            print(f"  - {item}", file=sys.stderr)
        return 1
    prior = REPO_ROOT / PRIOR
    if prior.is_file():
        completed = subprocess.run([sys.executable, str(prior)], cwd=REPO_ROOT)
        if completed.returncode != 0:
            return completed.returncode
    errors: list[str] = []
    gate = (
        REPO_ROOT
        / "archlucid-ui/src/app/(operator)/insights/compare-two-reviews/_sections/CompareGateOutcomeDeltaPanel.tsx"
    ).read_text(encoding="utf-8")
    if 'data-testid="compare-gate-outcome-nonzero-one-unsealed-not-load-failure"' not in gate:
        errors.append("Gate outcome panel must mount non-zero unsealed honesty")
    for name in ("CompareClassificationBandDeltaPanel.tsx", "CompareTreatmentBandDeltaPanel.tsx"):
        path = (
            REPO_ROOT
            / f"archlucid-ui/src/app/(operator)/insights/compare-two-reviews/_sections/{name}"
        )
        if "CompareVerdictPipelineIncompleteHonesty" not in path.read_text(encoding="utf-8"):
            errors.append(f"{name} must mount pipeline incomplete honesty")
    if errors:
        for item in errors:
            print(item, file=sys.stderr)
        return 1
    print("Score lift round 178 batch modules present.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
