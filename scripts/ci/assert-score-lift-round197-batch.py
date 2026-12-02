#!/usr/bin/env python3
"""Drift guard — score lift round 197 (meeting packet working views + share prerequisite)."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
REQUIRED_PATHS = [
    "archlucid-ui/src/lib/score-lift-round197-meeting-packet-share-prerequisite-batch-honesty.test.ts",
    "archlucid-ui/src/lib/score-lift-round197-meeting-packet-share-prerequisite-mounted-contract.test.ts",
]
PRIOR = "scripts/ci/assert-score-lift-round196-batch.py"
PACKET = REPO_ROOT / "archlucid-ui/src/components/reviews/ReviewMeetingPacketButton.tsx"
SHARE = REPO_ROOT / "archlucid-ui/src/components/ShareReviewPackageButton.tsx"


def main() -> int:
    missing = [item for item in REQUIRED_PATHS if not (REPO_ROOT / item).is_file()]
    if missing:
        print("Score lift round 197 drift — missing files:", file=sys.stderr)
        for item in missing:
            print(f"  - {item}", file=sys.stderr)
        return 1
    prior = REPO_ROOT / PRIOR
    if prior.is_file():
        completed = subprocess.run([sys.executable, str(prior)], cwd=REPO_ROOT)
        if completed.returncode != 0:
            return completed.returncode
    for path in (PACKET, SHARE):
        if not path.is_file():
            print(f"Score lift round 197 drift — missing {path.name}", file=sys.stderr)
            return 1
    packet = PACKET.read_text(encoding="utf-8")
    share = SHARE.read_text(encoding="utf-8")
    if "review-meeting-packet-working-view-" not in packet:
        print("ReviewMeetingPacketButton must mount working-view honesty", file=sys.stderr)
        return 1
    if 'testIdSuffix="share-review-package"' not in share:
        print("ShareReviewPackageButton must mount share-review-package prerequisite", file=sys.stderr)
        return 1
    print("Score lift round 197 batch modules present.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
