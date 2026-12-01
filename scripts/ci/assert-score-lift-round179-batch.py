#!/usr/bin/env python3
"""Drift guard — score lift round 179 (pack assignment and execution mode unsealed + pipeline discipline)."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
REQUIRED_PATHS = [
    "archlucid-ui/src/lib/architecture/compare-pack-assignment-nonzero-one-unsealed-not-load-failure-copy.ts",
    "archlucid-ui/src/lib/architecture/compare-execution-mode-nonzero-one-unsealed-not-load-failure-copy.ts",
    "archlucid-ui/src/lib/score-lift-round179-pack-execution-batch-honesty.test.ts",
    "archlucid-ui/src/lib/score-lift-round179-pack-execution-mounted-contract.test.ts",
]
PRIOR = "scripts/ci/assert-score-lift-round178-batch.py"


def main() -> int:
    missing = [r for r in REQUIRED_PATHS if not (REPO_ROOT / r).is_file()]
    if missing:
        print("Score lift round 179 drift — missing files:", file=sys.stderr)
        for item in missing:
            print(f"  - {item}", file=sys.stderr)
        return 1
    prior = REPO_ROOT / PRIOR
    if prior.is_file():
        completed = subprocess.run([sys.executable, str(prior)], cwd=REPO_ROOT)
        if completed.returncode != 0:
            return completed.returncode
    errors: list[str] = []
    for name, testid in (
        ("ComparePackAssignmentDeltaPanel.tsx", "compare-pack-assignment-nonzero-one-unsealed-not-load-failure"),
        ("CompareExecutionModeDeltaPanel.tsx", "compare-execution-mode-nonzero-one-unsealed-not-load-failure"),
    ):
        path = (
            REPO_ROOT
            / f"archlucid-ui/src/app/(operator)/insights/compare-two-reviews/_sections/{name}"
        )
        text = path.read_text(encoding="utf-8")
        if f'data-testid="{testid}"' not in text:
            errors.append(f"{name} must mount non-zero unsealed honesty")
        if "CompareVerdictPipelineIncompleteHonesty" not in text:
            errors.append(f"{name} must mount pipeline incomplete honesty")
    if errors:
        for item in errors:
            print(item, file=sys.stderr)
        return 1
    print("Score lift round 179 batch modules present.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
