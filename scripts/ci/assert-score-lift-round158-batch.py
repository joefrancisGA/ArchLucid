#!/usr/bin/env python3
"""Drift guard — score lift round 158 (SecureNow cutting-edge surface parity)."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
REQUIRED_PATHS = [
    "archlucid-ui/src/lib/infra-evidence/infrastructure-ask-ranked-path-topic-gate-copy.ts",
    "archlucid-ui/src/lib/score-lift-round158-batch-honesty.test.ts",
    "archlucid-ui/src/lib/score-lift-round158-cutting-edge-mounted-contract.test.ts",
]
PRIOR = "scripts/ci/assert-score-lift-round155-batch.py"


def main() -> int:
    missing = [r for r in REQUIRED_PATHS if not (REPO_ROOT / r).is_file()]
    if missing:
        print("Score lift round 158 drift — missing files:", file=sys.stderr)
        for item in missing:
            print(f"  - {item}", file=sys.stderr)
        return 1
    prior = REPO_ROOT / PRIOR
    if prior.is_file():
        completed = subprocess.run([sys.executable, str(prior)], cwd=REPO_ROOT)
        if completed.returncode != 0:
            return completed.returncode
    ask_client = REPO_ROOT / "archlucid-ui/src/app/(operator)/governance/infrastructure/ask/InfrastructureAskClient.tsx"
    factory = REPO_ROOT / "archlucid-ui/src/app/(operator)/governance/remediation-factory/RemediationFactoryClient.tsx"
    ask_text = ask_client.read_text(encoding="utf-8")
    factory_text = factory.read_text(encoding="utf-8")
    errors: list[str] = []
    if 'testId="infra-ask-cutting-edge-substrate"' not in ask_text:
        errors.append("Infrastructure Ask must mount infra-ask-cutting-edge-substrate")
    if "infra-ask-ranked-path-topic-gate" not in ask_text:
        errors.append("Infrastructure Ask must show ranked-path topic gate when path id absent")
    if 'testId="remediation-factory-cutting-edge-substrate"' not in factory_text:
        errors.append("Remediation factory header must mount remediation-factory-cutting-edge-substrate")
    if errors:
        for item in errors:
            print(item, file=sys.stderr)
        return 1
    print("Score lift round 158 batch modules present.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
