#!/usr/bin/env python3
"""Drift guard — score lift round 195 (meeting packet / print blocked prerequisite)."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
REQUIRED_PATHS = [
    "archlucid-ui/src/lib/score-lift-round195-meeting-packet-prerequisite-batch-honesty.test.ts",
    "archlucid-ui/src/lib/score-lift-round195-meeting-packet-prerequisite-mounted-contract.test.ts",
]
PRIOR = "scripts/ci/assert-score-lift-round194-batch.py"
MEETING_PACKET = REPO_ROOT / "archlucid-ui/src/components/reviews/ReviewMeetingPacketButton.tsx"
PACKAGE_PRINT = REPO_ROOT / "archlucid-ui/src/components/reviews/PackagePrintButton.tsx"
SUFFIXES = ("meeting-packet-print", "meeting-packet-export", "package-print")


def main() -> int:
    missing = [item for item in REQUIRED_PATHS if not (REPO_ROOT / item).is_file()]
    if missing:
        print("Score lift round 195 drift — missing files:", file=sys.stderr)
        for item in missing:
            print(f"  - {item}", file=sys.stderr)
        return 1
    prior = REPO_ROOT / PRIOR
    if prior.is_file():
        completed = subprocess.run([sys.executable, str(prior)], cwd=REPO_ROOT)
        if completed.returncode != 0:
            return completed.returncode

    for path in (MEETING_PACKET, PACKAGE_PRINT):
        if not path.is_file():
            print(f"Score lift round 195 drift — missing {path.name}", file=sys.stderr)
            return 1

    text = MEETING_PACKET.read_text(encoding="utf-8") + "\n" + PACKAGE_PRINT.read_text(encoding="utf-8")
    for suffix in SUFFIXES:
        if f'testIdSuffix="{suffix}"' not in text:
            print(f"Meeting packet / print must mount {suffix!r}", file=sys.stderr)
            return 1
    print("Score lift round 195 batch modules present.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
