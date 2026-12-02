#!/usr/bin/env python3
"""Drift guard — score lift round 172 (CE+AR pairing guard and fragment parity)."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
REQUIRED_PATHS = [
    "scripts/ci/assert_securenow_cutting_edge_agent_readiness_paired.py",
    "archlucid-ui/src/lib/score-lift-round172-ce-ar-pairing-batch-honesty.test.ts",
    "archlucid-ui/src/lib/score-lift-round172-ce-ar-pairing-mounted-contract.test.ts",
]
PRIOR = "scripts/ci/assert-score-lift-round171-batch.py"
PAIRING = "scripts/ci/assert_securenow_cutting_edge_agent_readiness_paired.py"


def main() -> int:
    missing = [r for r in REQUIRED_PATHS if not (REPO_ROOT / r).is_file()]
    if missing:
        print("Score lift round 172 drift — missing files:", file=sys.stderr)
        for item in missing:
            print(f"  - {item}", file=sys.stderr)
        return 1
    prior = REPO_ROOT / PRIOR
    if prior.is_file():
        completed = subprocess.run([sys.executable, str(prior)], cwd=REPO_ROOT)
        if completed.returncode != 0:
            return completed.returncode
    pairing = REPO_ROOT / PAIRING
    completed = subprocess.run([sys.executable, str(pairing)], cwd=REPO_ROOT)
    if completed.returncode != 0:
        return completed.returncode
    errors: list[str] = []
    checks: list[tuple[str, str, str]] = [
        (
            "archlucid-ui/src/components/digests/DigestsBrowseContent.tsx",
            "<>",
            "Digests browse must wrap cutting-edge and agent readiness in a fragment",
        ),
        (
            "archlucid-ui/src/app/(operator)/governance/findings/GovernanceFindingsQueueHeader.tsx",
            'testId="governance-findings-agent-readiness-substrate"',
            "Findings queue header must mount agent readiness substrate",
        ),
        (
            "archlucid-ui/src/app/(operator)/governance/remediation-factory/RemediationFactoryClient.tsx",
            'testId="remediation-factory-cutting-edge-substrate"',
            "Remediation factory must mount cutting-edge substrate",
        ),
    ]
    factory = (
        REPO_ROOT
        / "archlucid-ui/src/app/(operator)/governance/remediation-factory/RemediationFactoryClient.tsx"
    ).read_text(encoding="utf-8")
    ce_idx = factory.find('testId="remediation-factory-cutting-edge-substrate"')
    ar_idx = factory.find('testId="remediation-factory-agent-readiness-substrate"')
    if ce_idx == -1 or ar_idx == -1 or ce_idx > ar_idx:
        errors.append("Remediation factory factory-level strip must order cutting-edge before agent readiness")
    for relative_path, needle, message in checks:
        path = REPO_ROOT / relative_path
        if needle not in path.read_text(encoding="utf-8"):
            errors.append(message)
    if errors:
        for item in errors:
            print(item, file=sys.stderr)
        return 1
    print("Score lift round 172 batch modules present.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
