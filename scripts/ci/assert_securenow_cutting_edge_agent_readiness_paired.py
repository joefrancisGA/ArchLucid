#!/usr/bin/env python3
"""Fail when a UI module mounts cutting-edge substrate without agent-readiness substrate."""
from __future__ import annotations

import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
UI_SRC = REPO_ROOT / "archlucid-ui" / "src"
SKIP_RELATIVE = {
    "components/product-line/SecureNowCuttingEdgeSubstrateAuto.tsx",
    "components/product-line/SecureNowCuttingEdgeSubstrateAuto.test.tsx",
}
CE_MARKER = "<SecureNowCuttingEdgeSubstrateAuto"
AR_MARKER = "SecureNowAgentReadinessSubstrateAuto"


def collect_cutting_edge_without_agent_readiness(ui_src: Path) -> list[str]:
    """Return UI relative paths that mount cutting-edge substrate without agent readiness."""
    errors: list[str] = []
    for path in sorted(ui_src.rglob("*.tsx")):
        relative = path.relative_to(ui_src).as_posix()
        if relative in SKIP_RELATIVE or relative.endswith(".test.tsx"):
            continue
        text = path.read_text(encoding="utf-8")
        if CE_MARKER not in text:
            continue
        if AR_MARKER not in text:
            errors.append(relative)
    return errors


def main() -> int:
    errors = collect_cutting_edge_without_agent_readiness(UI_SRC)
    if errors:
        print("Cutting-edge without agent-readiness pairing:", file=sys.stderr)
        for item in errors:
            print(f"  - {item}", file=sys.stderr)
        return 1
    print("SecureNow cutting-edge and agent-readiness pairing OK.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
