#!/usr/bin/env python3
"""Suggest TECH_BACKLOG_OPEN cluster rows whose TB ranges are all Done in TECH_BACKLOG summary."""

from __future__ import annotations

import re
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
BACKLOG = REPO_ROOT / "docs/library/TECH_BACKLOG.md"
OPEN_MD = REPO_ROOT / "docs/library/TECH_BACKLOG_OPEN.md"

TB_ROW = re.compile(r"^\|\s*TB-(\d+)\s*\|(.+)$")
RANGE_IN_TEXT = re.compile(r"TB-(\d+)(?:\s*[–-]\s*TB-(\d+))?")


def is_done(cell_tail: str) -> bool:
    if "open" in cell_tail.lower() and "**open**" in cell_tail.lower():
        return False
    if "**Done**" in cell_tail or "~~" in cell_tail:
        return True
    if re.search(r"\bDone\b", cell_tail):
        return True
    return False


def load_done_ids() -> dict[int, bool]:
    done: dict[int, bool] = {}
    for line in BACKLOG.read_text(encoding="utf-8").splitlines():
        m = TB_ROW.match(line)
        if not m:
            continue
        tb_id = int(m.group(1))
        done[tb_id] = is_done(m.group(2))
    return done


def expand_ranges(text: str) -> list[int]:
    ids: list[int] = []
    for m in RANGE_IN_TEXT.finditer(text):
        start = int(m.group(1))
        end = int(m.group(2)) if m.group(2) else start
        if end < start:
            start, end = end, start
        ids.extend(range(start, end + 1))
    return ids


def main() -> int:
    done_map = load_done_ids()
    lines = OPEN_MD.read_text(encoding="utf-8").splitlines()
    in_open = False
    stale: list[str] = []
    partial: list[str] = []

    for line in lines:
        if line.startswith("## Open clusters"):
            in_open = True
            continue
        if in_open and line.startswith("## "):
            break
        if not in_open or not line.startswith("|") or line.startswith("| ---"):
            continue
        if line.count("|") < 4:
            continue
        parts = [p.strip() for p in line.split("|")]
        if len(parts) < 4:
            continue
        cluster = parts[1]
        ids_cell = parts[2]
        if "open" not in ids_cell.lower() and "open;" not in ids_cell.lower():
            continue
        ids = expand_ranges(ids_cell + " " + cluster)
        if not ids:
            continue
        missing = [i for i in ids if not done_map.get(i, False)]
        if not missing:
            stale.append(f"ALL_DONE\t{cluster}\t{ids_cell}")
        elif len(missing) < len(ids):
            partial.append(
                f"PARTIAL\t{cluster}\topen={missing[:8]}{'...' if len(missing)>8 else ''}"
            )

    for row in stale:
        print(row)
    for row in partial:
        print(row)
    print(f"summary\tall_done_rows={len(stale)}\tpartial_rows={len(partial)}", file=sys.stderr)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())