#!/usr/bin/env python3
"""Drift guard — score lift round 200 (manifest JSON download and copy prerequisite)."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
REQUIRED_PATHS = [
    "archlucid-ui/src/lib/score-lift-round200-manifest-json-prerequisite-batch-honesty.test.ts",
    "archlucid-ui/src/lib/score-lift-round200-manifest-json-prerequisite-mounted-contract.test.ts",
]
PRIOR = "scripts/ci/assert-score-lift-round199-batch.py"
DOWNLOAD = REPO_ROOT / "archlucid-ui/src/components/DownloadManifestButton.tsx"
COPY = REPO_ROOT / "archlucid-ui/src/components/CopyManifestButton.tsx"
SUFFIXES = ("download-manifest-json", "copy-manifest-json")


def main() -> int:
    missing = [item for item in REQUIRED_PATHS if not (REPO_ROOT / item).is_file()]
    if missing:
        print("Score lift round 200 drift — missing files:", file=sys.stderr)
        for item in missing:
            print(f"  - {item}", file=sys.stderr)
        return 1
    prior = REPO_ROOT / PRIOR
    if prior.is_file():
        completed = subprocess.run([sys.executable, str(prior)], cwd=REPO_ROOT)
        if completed.returncode != 0:
            return completed.returncode
    text = ""
    for path in (DOWNLOAD, COPY):
        if not path.is_file():
            print(f"Score lift round 200 drift — missing {path.name}", file=sys.stderr)
            return 1
        text += path.read_text(encoding="utf-8")
    for suffix in SUFFIXES:
        if f'testIdSuffix="{suffix}"' not in text:
            print(f"Manifest JSON actions must mount {suffix!r}", file=sys.stderr)
            return 1
    print("Score lift round 200 batch modules present.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
