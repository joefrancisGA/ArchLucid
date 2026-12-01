#!/usr/bin/env python3
"""Drift guard — score lift round 183 (compare empty path pipeline discipline)."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
REQUIRED_PATHS = [
    "archlucid-ui/src/lib/score-lift-round183-compare-empty-pipeline-batch-honesty.test.ts",
    "archlucid-ui/src/lib/score-lift-round183-compare-empty-pipeline-mounted-contract.test.ts",
]
PRIOR = "scripts/ci/assert-score-lift-round181-batch.py"
EMPTY_PIPELINE_PANELS = (
    "CompareGateOutcomeDeltaPanel.tsx",
    "CompareRoiHeadlineDeltaPanel.tsx",
    "CompareSemanticSupportBandDeltaPanel.tsx",
    "CompareClassificationBandDeltaPanel.tsx",
    "CompareTreatmentBandDeltaPanel.tsx",
    "CompareExecutionModeDeltaPanel.tsx",
)


def pipeline_mount_count(text: str) -> int:
    return text.count("<CompareVerdictPipelineIncompleteHonesty")


def main() -> int:
    missing = [r for r in REQUIRED_PATHS if not (REPO_ROOT / r).is_file()]
    if missing:
        print("Score lift round 183 drift — missing files:", file=sys.stderr)
        for item in missing:
            print(f"  - {item}", file=sys.stderr)
        return 1
    prior = REPO_ROOT / PRIOR
    if prior.is_file():
        completed = subprocess.run([sys.executable, str(prior)], cwd=REPO_ROOT)
        if completed.returncode != 0:
            return completed.returncode
    errors: list[str] = []
    for name in EMPTY_PIPELINE_PANELS:
        path = (
            REPO_ROOT
            / f"archlucid-ui/src/app/(operator)/insights/compare-two-reviews/_sections/{name}"
        )
        if pipeline_mount_count(path.read_text(encoding="utf-8")) < 2:
            errors.append(f"{name} must mount pipeline incomplete on empty and non-empty paths")
    if errors:
        for item in errors:
            print(item, file=sys.stderr)
        return 1
    print("Score lift round 183 batch modules present.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
