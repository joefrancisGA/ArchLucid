#!/usr/bin/env python3
"""Drift guard — score lift round 171 (open-gate and partial-capture substrate parity)."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
REQUIRED_PATHS = [
    "archlucid-ui/src/lib/score-lift-round171-open-gate-parity-batch-honesty.test.ts",
    "archlucid-ui/src/lib/score-lift-round171-open-gate-parity-mounted-contract.test.ts",
]
PRIOR = "scripts/ci/assert-score-lift-round170-batch.py"


def main() -> int:
    missing = [r for r in REQUIRED_PATHS if not (REPO_ROOT / r).is_file()]
    if missing:
        print("Score lift round 171 drift — missing files:", file=sys.stderr)
        for item in missing:
            print(f"  - {item}", file=sys.stderr)
        return 1
    prior = REPO_ROOT / PRIOR
    if prior.is_file():
        completed = subprocess.run([sys.executable, str(prior)], cwd=REPO_ROOT)
        if completed.returncode != 0:
            return completed.returncode
    errors: list[str] = []
    checks: list[tuple[str, str, str]] = [
        (
            "archlucid-ui/src/components/operator-home/OperatorHomeSecureNowCollectionBlockerStrip.tsx",
            'testId="operator-home-open-gate-agent-readiness-substrate"',
            "Operator home open gate must mount agent readiness substrate",
        ),
        (
            "archlucid-ui/src/app/(operator)/governance/needs-attention/_sections/NeedsAttentionInboxAllClearPartialHonesty.tsx",
            "needs-attention-inbox-all-clear-partial-capture-agent-readiness-substrate",
            "Needs-attention partial-capture all-clear must mount agent readiness substrate",
        ),
        (
            "archlucid-ui/src/app/(operator)/governance/remediation-factory/RemediationFactoryAttackPathReportSection.tsx",
            "<>",
            "Attack path report header must wrap cutting-edge and agent readiness in a fragment",
        ),
        (
            "archlucid-ui/src/app/(operator)/integrations/cloud-connections/_sections/CloudConnectionsPageShell.tsx",
            'testId="cloud-connections-agent-readiness-substrate"',
            "Cloud connections must keep agent readiness substrate",
        ),
    ]
    for relative_path, needle, message in checks:
        path = REPO_ROOT / relative_path
        if needle not in path.read_text(encoding="utf-8"):
            errors.append(message)
    if errors:
        for item in errors:
            print(item, file=sys.stderr)
        return 1
    print("Score lift round 171 batch modules present.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
