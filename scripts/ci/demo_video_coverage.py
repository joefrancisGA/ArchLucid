"""Assign demo-video coverage to UI route-traffic rows.

The traffic template is the screen catalog (stable IDs, tabs, and help topics).
ui_routes.md stays the narrative route guide. This module does not import-graph
the UI. A reviewer uses Shell + Parent to see which recorded chapters a change
can stale.

Run: python3 scripts/ci/demo_video_coverage.py --write
"""

from __future__ import annotations

import argparse
import sys
from pathlib import Path

_CI_DIR = Path(__file__).resolve().parent
if str(_CI_DIR) not in sys.path:
    sys.path.insert(0, str(_CI_DIR))

from archlucid_ui_route_catalog import INTERNAL_UX_RANKING_EXCLUDED_PATHS
from archlucid_ui_route_traffic_table import (
    TEMPLATE_DOC,
    is_internal_path,
    is_internal_ux_ranking_path,
    is_internal_ux_section,
    parse_rows,
)

REPO_ROOT = _CI_DIR.parents[1]
COVERAGE_DOC = REPO_ROOT / "docs/quality/DEMO_VIDEO_COVERAGE.md"
TABLE_START = "<!-- demo-video-coverage-table:start -->"
TABLE_END = "<!-- demo-video-coverage-table:end -->"

SCOPE_BUYER_SPINE = "buyer-spine"
SCOPE_LATER = "later-chapter"
SCOPE_OUT = "out-of-demo"

STATUS_GESTURE = "gesture-recorded"
STATUS_BLOCKED = "blocked-fixture"
STATUS_UNCOVERED = "uncovered"
STATUS_OUT = "out-of-demo"

CHAPTER_AL_01 = "AL-01"
CHAPTER_SN_01 = "SN-01"

# Paths are the traffic-template path cell, including dynamic segments.
AL_01_PATHS = frozenset(
    {
        "/",
        "/architecture/reviews",
        "/architecture/reviews/[reviewId]",
        "/architecture/reviews/[reviewId]/findings/[findingId]",
    }
)

# Sample page is the recorded stand-in. The factory is the chapter's real screen.
SN_01_GESTURE_PATHS = frozenset({"/securenow-sample"})
SN_01_BLOCKED_PATHS = frozenset({"/security/remediation-factory"})

_MARKETING_PREFIXES = (
    "/accessibility",
    "/compliance-journey",
    "/demo",
    "/faq",
    "/get-started",
    "/live-demo",
    "/pricing",
    "/privacy",
    "/quick-scan",
    "/quick-start",
    "/securenow-sample",
    "/securenow-sku",
    "/security-trust",
    "/see-it",
    "/showcase",
    "/signup",
    "/trust",
    "/try",
    "/welcome",
    "/why",
    "/why-securenow",
)

_SCOPE_ORDER = {
    SCOPE_BUYER_SPINE: 0,
    SCOPE_LATER: 1,
    SCOPE_OUT: 2,
}


def parent_route(path: str) -> str:
    """URL path without a query, so tab rows share the page they render on."""
    return path.split("?", 1)[0]


def is_out_of_demo(path: str, section: str) -> bool:
    """Auth, internal, and buyer-ranking exclusions are not demo chapters."""
    if section.strip().casefold() == "auth" or path.startswith("/auth"):
        return True

    if path == "/403":
        return True

    if is_internal_ux_section(section) or is_internal_ux_ranking_path(path):
        return True

    bare = parent_route(path)

    return bare in INTERNAL_UX_RANKING_EXCLUDED_PATHS or is_internal_path(path)


def shell_for(path: str, section: str) -> str:
    """Coarse chrome a diff can stale. Not a component import list."""
    if section.strip().casefold() == "auth" or path.startswith("/auth") or path == "/403":
        return "auth flow"

    if is_internal_ux_section(section) or is_internal_ux_ranking_path(path) or is_internal_path(path):
        return "internal shell"

    if path.startswith("/help"):
        return "help center"

    if path.startswith("/security/") or path.startswith("/compliance/"):
        return "SecureNow operator shell"

    if path.startswith("/administration/securenow"):
        return "SecureNow admin shell"

    bare = parent_route(path)

    for prefix in _MARKETING_PREFIXES:
        if bare == prefix or bare.startswith(prefix + "/"):
            return "marketing shell"

    return "operator shell"


def assign_screen(path: str, section: str) -> dict[str, str]:
    """Classify one traffic-template path."""
    parent = parent_route(path)
    shell = shell_for(path, section)

    if path in AL_01_PATHS:
        return {
            "scope": SCOPE_BUYER_SPINE,
            "chapter": CHAPTER_AL_01,
            "status": STATUS_GESTURE,
            "shell": shell,
            "parent": parent,
        }

    if path in SN_01_GESTURE_PATHS:
        return {
            "scope": SCOPE_BUYER_SPINE,
            "chapter": CHAPTER_SN_01,
            "status": STATUS_GESTURE,
            "shell": shell,
            "parent": parent,
        }

    if path in SN_01_BLOCKED_PATHS:
        return {
            "scope": SCOPE_BUYER_SPINE,
            "chapter": CHAPTER_SN_01,
            "status": STATUS_BLOCKED,
            "shell": shell,
            "parent": parent,
        }

    if is_out_of_demo(path, section):
        return {
            "scope": SCOPE_OUT,
            "chapter": "—",
            "status": STATUS_OUT,
            "shell": shell,
            "parent": parent,
        }

    return {
        "scope": SCOPE_LATER,
        "chapter": "—",
        "status": STATUS_UNCOVERED,
        "shell": shell,
        "parent": parent,
    }


def load_template_rows() -> list[dict[str, str]]:
    text = TEMPLATE_DOC.read_text(encoding="utf-8")
    rows = parse_rows(text)

    if not rows:
        raise ValueError(f"No traffic rows parsed from {TEMPLATE_DOC}")

    return rows


def coverage_rows(template_rows: list[dict[str, str]] | None = None) -> list[dict[str, str]]:
    source = template_rows if template_rows is not None else load_template_rows()
    assigned: list[dict[str, str]] = []

    for row in source:
        screen = assign_screen(row["path"], row["section"])
        assigned.append(
            {
                "id": row["id"],
                "path": row["path"],
                "section": row["section"],
                **screen,
            }
        )

    assigned.sort(key=lambda row: (_SCOPE_ORDER[row["scope"]], row["section"], row["path"], row["id"]))

    return assigned


def render_table(rows: list[dict[str, str]] | None = None) -> str:
    covered = rows if rows is not None else coverage_rows()
    buyer = sum(1 for row in covered if row["scope"] == SCOPE_BUYER_SPINE)
    later = sum(1 for row in covered if row["scope"] == SCOPE_LATER)
    outside = sum(1 for row in covered if row["scope"] == SCOPE_OUT)
    lines = [
        f"**Rows:** {len(covered)}. **Buyer spine:** {buyer}. **Later chapter:** {later}. **Out of demo:** {outside}.",
        "",
        "| ID | Path | Section | Scope | Chapter | Status | Shell | Parent |",
        "|----|------|---------|-------|---------|--------|-------|--------|",
    ]

    for row in covered:
        lines.append(
            "| {id} | `{path}` | {section} | {scope} | {chapter} | {status} | {shell} | `{parent}` |".format(
                **row
            )
        )

    return "\n".join(lines) + "\n"


def replace_table(document: str, table: str) -> str:
    start = document.find(TABLE_START)
    end = document.find(TABLE_END)

    if start < 0 or end < 0 or end < start:
        raise ValueError("Coverage document is missing the table markers")

    prefix = document[: start + len(TABLE_START)]
    suffix = document[end:]

    return f"{prefix}\n\n{table}\n{suffix}"


def write_coverage_table(doc: Path = COVERAGE_DOC) -> str:
    document = doc.read_text(encoding="utf-8")
    updated = replace_table(document, render_table())
    doc.write_text(updated, encoding="utf-8")

    return updated


def main() -> int:
    parser = argparse.ArgumentParser(description="Refresh the demo-video coverage table")
    parser.add_argument("--write", action="store_true", help="Write the table into the coverage doc")
    args = parser.parse_args()

    if args.write:
        write_coverage_table()
        print(f"Updated {COVERAGE_DOC}")

        return 0

    sys.stdout.write(render_table())

    return 0


if __name__ == "__main__":
    raise SystemExit(main())
