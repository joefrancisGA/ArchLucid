#!/usr/bin/env python3
"""Drift guard — score lift round 182 (gate and ROI empty path pipeline discipline)."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
REQUIRED_PATHS = [
    "archlucid-ui/src/lib/score-lift-round182-gate-roi-empty-pipeline-batch-honesty.test.ts",
    "archlucid-ui/src/lib/score-lift-round182-gate-roi-empty-pipeline-mounted-contract.test.ts",
]
PRIOR = "scripts/ci/assert-score-lift-round180-batch.py"


def pipeline_mount_count(text: str) -> int:
    return text.count("CompareVerdictPipelineIncompleteHonesty")


def main() -> int:
    missing = [r for r in REQUIRED_PATHS if not (REPO_ROOT / r).is_file()]
    if missing:
        print("Score lift round 182 drift — missing files:", file=sys.stderr)
        for item in missing:
            print(f"  - {item}", file=sys.stderr)
        return 1
    prior = REPO_ROOT / PRIOR
    if prior.is_file():
        completed = subprocess.run([sys.executable, str(prior)], cwd=REPO_ROOT)
        if completed.returncode != 0:
            return completed.returncode
    errors: list[str] = []
    for name in ("CompareGateOutcomeDeltaPanel.tsx", "CompareRoiHeadlineDeltaPanel.tsx"):
        path = (
            REPO_ROOT
            / f"archlucid-ui/src/app/(operator)/insights/compare-two-reviews/_sections/{name}"
        )
        if not path.is_file():
            errors.append(f"Score lift round 182 drift — missing panel file: {path}")
            continue
        if pipeline_mount_count(path.read_text(encoding="utf-8")) < 2:
            errors.append(f"{name} must mount pipeline incomplete on empty and non-empty paths")
    if errors:
        for item in errors:
            print(item, file=sys.stderr)
        return 1
    print("Score lift round 182 batch modules present.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
