#!/usr/bin/env python3
"""Drift guard — score lift round 170 (SecureNow administration AR parity beside CE)."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
REQUIRED_PATHS = [
    "archlucid-ui/src/lib/score-lift-round170-admin-ar-batch-honesty.test.ts",
    "archlucid-ui/src/lib/score-lift-round170-admin-ar-mounted-contract.test.ts",
]
PRIOR = "scripts/ci/assert-score-lift-round169-batch.py"
ADMIN_AR_CHECKS: list[tuple[str, str]] = [
    (
        "archlucid-ui/src/app/(operator)/administration/securenow-quote-packet/SecureNowQuotePacketPageView.tsx",
        'testId="securenow-quote-packet-agent-readiness-substrate"',
    ),
    (
        "archlucid-ui/src/app/(operator)/administration/securenow-pilot-spine/SecureNowPilotSpinePageView.tsx",
        'testId="securenow-pilot-spine-agent-readiness-substrate"',
    ),
    (
        "archlucid-ui/src/app/(operator)/administration/securenow-pilot-decision/SecureNowPilotDecisionPageView.tsx",
        'testId="securenow-pilot-decision-agent-readiness-substrate"',
    ),
    (
        "archlucid-ui/src/app/(operator)/administration/securenow-reviewer-packet/SecureNowReviewerPacketPageView.tsx",
        'testId="securenow-reviewer-packet-agent-readiness-substrate"',
    ),
    (
        "archlucid-ui/src/app/(operator)/administration/securenow-self-service/SecureNowSelfServicePageView.tsx",
        'testId="securenow-self-service-agent-readiness-substrate"',
    ),
    (
        "archlucid-ui/src/app/(operator)/administration/securenow-sponsor-path/SecureNowSponsorPathPageView.tsx",
        'testId="securenow-sponsor-path-agent-readiness-substrate"',
    ),
]


def main() -> int:
    missing = [r for r in REQUIRED_PATHS if not (REPO_ROOT / r).is_file()]
    if missing:
        print("Score lift round 170 drift — missing files:", file=sys.stderr)
        for item in missing:
            print(f"  - {item}", file=sys.stderr)
        return 1
    prior = REPO_ROOT / PRIOR
    if prior.is_file():
        completed = subprocess.run([sys.executable, str(prior)], cwd=REPO_ROOT)
        if completed.returncode != 0:
            return completed.returncode
    errors: list[str] = []
    for relative_path, needle in ADMIN_AR_CHECKS:
        path = REPO_ROOT / relative_path
        if needle not in path.read_text(encoding="utf-8"):
            errors.append(f"{relative_path} must mount {needle}")
    if errors:
        for item in errors:
            print(item, file=sys.stderr)
        return 1
    print("Score lift round 170 batch modules present.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
