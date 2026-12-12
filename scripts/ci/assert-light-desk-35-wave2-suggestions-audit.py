#!/usr/bin/env python3
"""Verify Dec 2026 light-desk wave 2 (35) codable follow-ups against engineering artifacts on trunk."""
from __future__ import annotations

import json
import subprocess
import sys
from pathlib import Path
from typing import Any

REPO = Path(__file__).resolve().parents[2]
MANIFEST = REPO / "docs" / "assessments" / "light-desk-35-wave2-codable-follow-ups.v1.json"


def check_file_contains(rel: str, needle: str) -> str | None:
    path = REPO / rel
    if not path.is_file():
        return f"missing file {rel}"
    if needle and needle not in path.read_text(encoding="utf-8"):
        return f"{rel} lacks {needle!r}"
    return None


def check_file_exists(rel: str) -> str | None:
    path = REPO / rel
    if not path.is_file():
        return f"missing file {rel}"
    return None


def check_run_python(rel: str) -> str | None:
    path = REPO / rel
    if not path.is_file():
        return f"missing script {rel}"
    completed = subprocess.run([sys.executable, str(path)], cwd=REPO)
    if completed.returncode != 0:
        return f"{rel} exited {completed.returncode}"
    return None


def run_check(check: dict[str, Any]) -> str | None:
    kind = check.get("type")
    rel = check.get("path", "")
    if kind == "file_contains":
        return check_file_contains(rel, check.get("needle", ""))
    if kind == "file_exists":
        return check_file_exists(rel)
    if kind == "run_python":
        return check_run_python(rel)
    return f"unknown check type {kind!r}"


def main() -> int:
    if not MANIFEST.is_file():
        print(f"Light desk wave2 audit — missing manifest {MANIFEST.relative_to(REPO)}", file=sys.stderr)
        return 1
    manifest = json.loads(MANIFEST.read_text(encoding="utf-8"))
    items = manifest.get("items", [])
    if len(items) != 35:
        print(f"Light desk wave2 audit — expected 35 items, got {len(items)}", file=sys.stderr)
        return 1

    missing: list[str] = []
    for item in items:
        item_id = item.get("id")
        for check in item.get("checks", []):
            error = run_check(check)
            if error is not None:
                missing.append(f"#{item_id} ({item.get('suggestion', '')[:60]}…): {error}")

    if missing:
        print("Light desk wave2 audit — gaps:", file=sys.stderr)
        for line in missing:
            print(f"  - {line}", file=sys.stderr)
        return 1

    print("Light desk wave2 audit: all 35 engineering closures verified.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())