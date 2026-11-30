#!/usr/bin/env python3
"""Drift guard — score lift round 169 (infra Ask substrate pair + admin AR parity)."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
REQUIRED_PATHS = [
    "archlucid-ui/src/lib/score-lift-round169-infra-ask-substrate-batch-honesty.test.ts",
    "archlucid-ui/src/lib/score-lift-round169-infra-ask-substrate-mounted-contract.test.ts",
]
PRIOR = "scripts/ci/assert-score-lift-round168-batch.py"


def main() -> int:
    missing = [r for r in REQUIRED_PATHS if not (REPO_ROOT / r).is_file()]
    if missing:
        print("Score lift round 169 drift — missing files:", file=sys.stderr)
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
            "archlucid-ui/src/app/(operator)/governance/infrastructure/ask/InfrastructureAskClient.tsx",
            "<>",
            "Infrastructure Ask must wrap agent readiness and cutting-edge substrates in one fragment",
        ),
        (
            "archlucid-ui/src/app/(operator)/administration/connection-status/AdministrationConnectionStatusPageClient.tsx",
            'testId="administration-connection-status-agent-readiness-substrate"',
            "Connection status must mount agent readiness substrate",
        ),
        (
            "archlucid-ui/src/app/(operator)/insights/workspace-health/_sections/WorkspaceHealthPageView.tsx",
            'testId="workspace-health-agent-readiness-substrate"',
            "Workspace health must mount agent readiness substrate",
        ),
        (
            "archlucid-ui/src/app/(operator)/governance/needs-attention/_sections/NeedsAttentionInboxAllClearPartialHonesty.tsx",
            'testId="needs-attention-inbox-all-clear-agent-readiness-substrate"',
            "Needs-attention all-clear must mount agent readiness substrate",
        ),
        (
            "archlucid-ui/src/components/product-line/SecureNowReviewerHomeSection.tsx",
            'testId="securenow-reviewer-home-agent-readiness-substrate"',
            "Reviewer home must mount agent readiness substrate",
        ),
    ]
    for relative_path, needle, message in checks:
        path = REPO_ROOT / relative_path
        if needle not in path.read_text(encoding="utf-8"):
            errors.append(message)
    ask = (
        REPO_ROOT
        / "archlucid-ui/src/app/(operator)/governance/infrastructure/ask/InfrastructureAskClient.tsx"
    ).read_text(encoding="utf-8")
    fragment_anchor = 'testId="infra-ask-agent-readiness-substrate"'
    if fragment_anchor not in ask or ask.count(fragment_anchor) != 1:
        errors.append("Infrastructure Ask must mount agent readiness substrate once")
    if errors:
        for item in errors:
            print(item, file=sys.stderr)
        return 1
    print("Score lift round 169 batch modules present.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
