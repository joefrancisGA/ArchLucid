#!/usr/bin/env python3
"""Drift guard — score lift round 159 (SecureNow light-desk top-12 parity)."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
REQUIRED_PATHS = [
    "archlucid-ui/src/lib/infra-evidence/infrastructure-ask-drift-topic-scope-copy.ts",
    "archlucid-ui/src/lib/score-lift-round159-batch-honesty.test.ts",
    "archlucid-ui/src/lib/score-lift-round159-wave-light-desk-mounted-contract.test.ts",
]
PRIOR = "scripts/ci/assert-score-lift-round158-batch.py"


def main() -> int:
    missing = [r for r in REQUIRED_PATHS if not (REPO_ROOT / r).is_file()]
    if missing:
        print("Score lift round 159 drift — missing files:", file=sys.stderr)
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
            "archlucid-ui/src/app/(operator)/governance/infrastructure/remediation/RemediationWorkbenchClient.tsx",
            'testId="infra-remediation-cutting-edge-substrate"',
            "Remediation workbench must mount cutting-edge substrate",
        ),
        (
            "archlucid-ui/src/app/(operator)/governance/infrastructure/drift/DriftWorkbenchClient.tsx",
            'testId="infra-drift-cutting-edge-substrate"',
            "Drift workbench must mount cutting-edge substrate",
        ),
        (
            "archlucid-ui/src/app/(operator)/governance/infrastructure/ask/InfrastructureAskClient.tsx",
            "infra-ask-drift-topic-scope",
            "Infrastructure Ask must show drift topic scope when diff id is present",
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
    print("Score lift round 159 batch modules present.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
