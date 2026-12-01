#!/usr/bin/env python3
"""Drift guard — score lift round 187 (deliverables secondary blocked prerequisite)."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
REQUIRED_PATHS = [
    "archlucid-ui/src/lib/score-lift-round187-deliverables-secondary-prerequisite-batch-honesty.test.ts",
    "archlucid-ui/src/lib/score-lift-round187-deliverables-secondary-prerequisite-mounted-contract.test.ts",
]
PRIOR = "scripts/ci/assert-score-lift-round186-batch.py"
SECONDARY_SUFFIXES = (
    "docx",
    "request-json",
    "secondary-exports",
    "evidence-bundle",
    "bundle-zip",
    "review-export-zip",
)


def main() -> int:
    missing = [r for r in REQUIRED_PATHS if not (REPO_ROOT / r).is_file()]
    if missing:
        print("Score lift round 187 drift — missing files:", file=sys.stderr)
        for item in missing:
            print(f"  - {item}", file=sys.stderr)
        return 1
    prior = REPO_ROOT / PRIOR
    if prior.is_file():
        completed = subprocess.run([sys.executable, str(prior)], cwd=REPO_ROOT)
        if completed.returncode != 0:
            return completed.returncode
    section_path = (
        REPO_ROOT
        / "archlucid-ui/src/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailArtifactsExportsSection.tsx"
    )
    try:
        section = section_path.read_text(encoding="utf-8")
    except FileNotFoundError:
        print(
            f"Score lift round 187 drift — missing section file: {section_path.relative_to(REPO_ROOT)}",
            file=sys.stderr,
        )
        return 1
    for suffix in SECONDARY_SUFFIXES:
        if f'testIdSuffix="{suffix}"' not in section:
            print(f"RunDetailArtifactsExportsSection must mount prerequisite suffix {suffix!r}", file=sys.stderr)
            return 1
    print("Score lift round 187 batch modules present.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
