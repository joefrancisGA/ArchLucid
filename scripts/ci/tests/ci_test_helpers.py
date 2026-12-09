"""Shared helpers for scripts/ci/tests."""

from __future__ import annotations

import re
import sys
from pathlib import Path
from re import Match

PYTHON: str = sys.executable
REPO_ROOT: Path = Path(__file__).resolve().parents[3]

HONESTY_FALSE_CLAIM_LOOKBACK_CHARS = 160

# Suffix of text immediately before a false-claim regex match that counts as an explicit negation.
NEGATED_FALSE_CLAIM_PREFIX_RE = re.compile(
    r"(?:"
    r"\bnot(?:\s+(?:a|an|any|the))?\s*"
    r"|(?:\bdo\s+not|\bdon['\u2019]t)(?:\s+(?:claim|imply|assert|say))?(?:\s+\w+){0,12}\s*"
    r")$",
    re.IGNORECASE,
)


def join_honesty_corpus(*parts: str) -> str:
    return "\n\n".join(parts)


def is_negated_false_claim_before_match(text: str, match_start: int) -> bool:
    prefix = text[max(0, match_start - HONESTY_FALSE_CLAIM_LOOKBACK_CHARS) : match_start].rstrip()

    if not prefix:
        return False

    return NEGATED_FALSE_CLAIM_PREFIX_RE.search(prefix) is not None


def first_non_negated_pattern_match(text: str, pattern: re.Pattern[str]) -> Match[str] | None:
    for match in pattern.finditer(text):
        if is_negated_false_claim_before_match(text, match.start()):
            continue

        return match

    return None


def read_text_union(*paths: Path) -> str:
    return "".join(path.read_text(encoding="utf-8") for path in paths if path.is_file())


def read_controller_union(controller_path: Path) -> str:
    """Read a controller file and any sibling partials (Foo.cs + Foo.*.cs)."""
    directory = controller_path.parent
    stem = controller_path.stem
    partials = sorted(directory.glob(f"{stem}.*.cs"))
    return read_text_union(controller_path, *partials)
