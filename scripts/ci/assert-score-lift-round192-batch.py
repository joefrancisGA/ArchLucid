#!/usr/bin/env python3
"""Drift guard — score lift round 192 (audit click prerequisite gate)."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
REQUIRED_PATHS = [
    "archlucid-ui/src/lib/runs/run-scoped-audit-export-click-prerequisite.ts",
    "archlucid-ui/src/lib/score-lift-round192-audit-click-prerequisite-batch-honesty.test.ts",
    "archlucid-ui/src/lib/score-lift-round192-audit-click-prerequisite-mounted-contract.test.ts",
]
PRIOR = "scripts/ci/assert-score-lift-round191-batch.py"


def main() -> int:
    missing = [item for item in REQUIRED_PATHS if not (REPO_ROOT / item).is_file()]
    if missing:
        print("Score lift round 192 drift — missing files:", file=sys.stderr)
        for item in missing:
            print(f"  - {item}", file=sys.stderr)
        return 1
    prior = REPO_ROOT / PRIOR
    if prior.is_file():
        completed = subprocess.run([sys.executable, str(prior)], cwd=REPO_ROOT)
        if completed.returncode != 0:
            return completed.returncode
    button = (
        REPO_ROOT / "archlucid-ui/src/components/runs/RunScopedAuditExportButton.tsx"
    ).read_text(encoding="utf-8")
    if "runScopedAuditExportClickNamesPrerequisite" not in button:
        print("RunScopedAuditExportButton must gate the click prerequisite", file=sys.stderr)
        return 1
    if 'setClickBlockKind("other")' not in button:
        print("RunScopedAuditExportButton must mark role and career blocks as other", file=sys.stderr)
        return 1
    print("Score lift round 192 batch modules present.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
