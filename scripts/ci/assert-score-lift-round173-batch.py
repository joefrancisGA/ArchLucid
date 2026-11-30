#!/usr/bin/env python3
"""Drift guard — score lift round 173 (compare seal parity and pairing unit coverage)."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
REQUIRED_PATHS = [
    "scripts/ci/tests/test_assert_securenow_cutting_edge_agent_readiness_paired.py",
    "archlucid-ui/src/lib/score-lift-round173-compare-seal-batch-honesty.test.ts",
    "archlucid-ui/src/lib/score-lift-round173-compare-seal-mounted-contract.test.ts",
]
PRIOR = "scripts/ci/assert-score-lift-round172-batch.py"
PAIRING_TEST = "scripts/ci/tests/test_assert_securenow_cutting_edge_agent_readiness_paired.py"
VERDICT = REPO_ROOT / "archlucid-ui/src/components/compare/CompareVerdictSummary.tsx"
VERDICT_TESTID = 'data-testid="compare-verdict-delta-counts-two-sealed"'
VERDICT_COPY = "ARCHITECTURE_COMPARE_DELTA_COUNTS_TWO_SEALED_FOOTNOTE"


def main() -> int:
    missing = [r for r in REQUIRED_PATHS if not (REPO_ROOT / r).is_file()]
    if missing:
        print("Score lift round 173 drift — missing files:", file=sys.stderr)
        for item in missing:
            print(f"  - {item}", file=sys.stderr)
        return 1
    prior = REPO_ROOT / PRIOR
    if prior.is_file():
        completed = subprocess.run([sys.executable, str(prior)], cwd=REPO_ROOT)
        if completed.returncode != 0:
            return completed.returncode
    completed = subprocess.run(
        [sys.executable, "-m", "unittest", str(REPO_ROOT / PAIRING_TEST)],
        cwd=REPO_ROOT,
    )
    if completed.returncode != 0:
        return completed.returncode
    if not VERDICT.is_file():
        print("CompareVerdictSummary.tsx missing", file=sys.stderr)
        return 1
    verdict_text = VERDICT.read_text(encoding="utf-8")
    errors: list[str] = []
    if VERDICT_COPY not in verdict_text:
        errors.append("CompareVerdictSummary must import compare delta counts two-sealed footnote copy")
    if VERDICT_TESTID not in verdict_text:
        errors.append("CompareVerdictSummary must mount compare-verdict-delta-counts-two-sealed test id")
    if errors:
        for item in errors:
            print(item, file=sys.stderr)
        return 1
    print("Score lift round 173 batch modules present.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
