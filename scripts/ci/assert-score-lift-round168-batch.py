#!/usr/bin/env python3
"""Drift guard — score lift round 168 (infra agent-readiness parity beside cutting-edge)."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
REQUIRED_PATHS = [
    "archlucid-ui/src/lib/score-lift-round168-agent-readiness-batch-honesty.test.ts",
    "archlucid-ui/src/lib/score-lift-round168-agent-readiness-mounted-contract.test.ts",
]
PRIOR = "scripts/ci/assert-score-lift-round167-batch.py"


def main() -> int:
    missing = [r for r in REQUIRED_PATHS if not (REPO_ROOT / r).is_file()]
    if missing:
        print("Score lift round 168 drift — missing files:", file=sys.stderr)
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
            "archlucid-ui/src/app/(operator)/governance/infrastructure/drift/DriftWorkbenchClient.tsx",
            'testId="infra-drift-agent-readiness-substrate"',
            "Drift workbench must mount agent readiness substrate",
        ),
        (
            "archlucid-ui/src/app/(operator)/governance/infrastructure/remediation/RemediationWorkbenchClient.tsx",
            "<>",
            "Remediation workbench must wrap cutting-edge and agent readiness in a fragment",
        ),
        (
            "archlucid-ui/src/app/(operator)/governance/infrastructure/_sections/InfrastructureOverviewClient.tsx",
            'testId="infrastructure-overview-cutting-edge-substrate"',
            "Infrastructure overview must mount cutting-edge substrate",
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
    print("Score lift round 168 batch modules present.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())