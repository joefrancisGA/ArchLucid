#!/usr/bin/env python3
"""Rebuild H2 quick-link lines for ranks >= 39 from RESPONSE_PLAN.md headers."""

from __future__ import annotations

import re
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
H2_PATH = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"
LIBRARY = REPO_ROOT / "docs/library"
ANCHOR = "**Interactive copy:**"
RANK_IN_PLAN_RE = re.compile(r"response plan \(rank #(\d+)\)", re.IGNORECASE)
PIN_RE = re.compile(r"\*\*Pin:\*\* \[`([^`]+)`\]", re.IGNORECASE)
CROSSWALK_RE = re.compile(r"\*\*Crosswalk:\*\* \[`([^`]+)`\]", re.IGNORECASE)
TITLE_RE = re.compile(r"^#\s+(.+?)\s+—\s+response plan", re.IGNORECASE | re.MULTILINE)


def collect_links() -> dict[int, str]:
    by_rank: dict[int, tuple[str, str, str, str]] = {}
    for plan_path in LIBRARY.glob("*_RESPONSE_PLAN.md"):
        text = plan_path.read_text(encoding="utf-8")
        rank_match = RANK_IN_PLAN_RE.search(text)
        if not rank_match:
            continue
        rank = int(rank_match.group(1))
        if rank < 39:
            continue
        pin_match = PIN_RE.search(text)
        crosswalk_match = CROSSWALK_RE.search(text)
        if not pin_match or not crosswalk_match:
            continue
        title_match = TITLE_RE.search(text)
        short_title = title_match.group(1) if title_match else plan_path.stem
        if len(short_title) > 72:
            short_title = short_title[:69] + "…"
        plan_file = plan_path.name
        pin_file = pin_match.group(1)
        crosswalk_file = crosswalk_match.group(1)
        by_rank[rank] = (short_title, plan_file, pin_file, crosswalk_file)

    lines: dict[int, str] = {}
    for rank, (short_title, plan_file, pin_file, crosswalk_file) in sorted(by_rank.items()):
        lines[rank] = (
            f"**Rank {rank} ({short_title}):** [`{plan_file}`]({plan_file}) · "
            f"pin [`{pin_file}`]({pin_file}) · crosswalk [`{crosswalk_file}`]({crosswalk_file})."
        )
    return lines


def main() -> None:
    h2_text = H2_PATH.read_text(encoding="utf-8")
    head, tail = h2_text.split(ANCHOR, 1)
    kept = [line for line in head.splitlines() if not re.match(r"\*\*Rank (3[9]|[4-9]\d|100) ", line)]
    extension = [collect_links()[rank] for rank in sorted(collect_links())]
    new_head = "\n".join(kept).rstrip() + "\n\n" + "\n\n".join(extension) + "\n\n"
    H2_PATH.write_text(new_head + ANCHOR + tail, encoding="utf-8")


if __name__ == "__main__":
    main()