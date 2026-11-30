#!/usr/bin/env python3
"""Drift guard — score lift round 167 (SecureNow cutting-edge execution-mode honesty)."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
REQUIRED_PATHS = [
    "archlucid-ui/src/lib/product-line/securenow-cutting-edge-execution-mode-unavailable-copy.ts",
    "archlucid-ui/src/lib/product-line/securenow-agent-readiness-execution-mode-unavailable-copy.ts",
    "archlucid-ui/src/components/product-line/SecureNowSubstrateExecutionModeUnavailableStrip.tsx",
    "archlucid-ui/src/lib/score-lift-round167-cutting-edge-batch-honesty.test.ts",
    "archlucid-ui/src/lib/score-lift-round167-cutting-edge-mounted-contract.test.ts",
    "archlucid-ui/src/components/product-line/SecureNowCuttingEdgeSubstrateAuto.test.tsx",
]
PRIOR = "scripts/ci/assert-score-lift-round166-batch.py"


def main() -> int:
    missing = [r for r in REQUIRED_PATHS if not (REPO_ROOT / r).is_file()]
    if missing:
        print("Score lift round 167 drift — missing files:", file=sys.stderr)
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
            "archlucid-ui/src/components/product-line/SecureNowCuttingEdgeSubstrateAuto.tsx",
            "SecureNowSubstrateExecutionModeUnavailableStrip",
            "Cutting-edge Auto must render execution-mode unavailable strip",
        ),
        (
            "archlucid-ui/src/components/product-line/SecureNowAgentReadinessSubstrateAuto.tsx",
            "executionMode.mode === null",
            "Agent readiness Auto must branch on null execution mode",
        ),
        (
            "archlucid-ui/src/app/(operator)/governance/infrastructure/remediation/RemediationWorkbenchClient.tsx",
            'testId="infra-remediation-agent-readiness-substrate"',
            "Infra remediation workbench must mount agent readiness substrate",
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
    print("Score lift round 167 batch modules present.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())