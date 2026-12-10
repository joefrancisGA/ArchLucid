"""Shared helpers for scripts/ci/tests."""

from __future__ import annotations

import re
import sys
from pathlib import Path
from re import Match
from typing import Optional

PYTHON: str = sys.executable


def find_repo_root(*, start: Path | None = None) -> Path:
    """Walk upward from `start` (or this file) until the ArchLucid repo root is found."""

    current = (start or Path(__file__)).resolve()
    if current.is_file():
        current = current.parent

    for parent in [current, *current.parents]:
        if (parent / "global.json").is_file() and (parent / "docs" / "library").is_dir():
            return parent

    raise RuntimeError("ArchLucid repo root not found (expected global.json and docs/library)")


REPO_ROOT: Path = find_repo_root()

# Lookback must cover a typical markdown bullet with bold negation ("**Do not** claim …") on one line.
# 160 chars ~= one long disclaimer line plus a short bullet prefix; see test_ci_test_helpers_negation.
HONESTY_FALSE_CLAIM_LOOKBACK_CHARS = 160
HONESTY_NEGATION_MAX_INTERVENING_WORDS = 12

NEGATED_FALSE_CLAIM_PREFIX_RE = re.compile(
    r"(?:"
    r"\bnot(?:\s+(?:a|an|any|the))?\s*"
    rf"|(?:\bdo\s+not|\bdon['\u2019]t)(?:\s+(?:claim|imply|assert|say))?"
    rf"(?:\s+[\w'-]+|[:;,.]|[\u2010-\u2015\u2212-]){{0,{HONESTY_NEGATION_MAX_INTERVENING_WORDS}}}\s*"
    rf"|(?:\bdoes\s+not\b(?:\s+[\w'-]+){{0,{HONESTY_NEGATION_MAX_INTERVENING_WORDS}}}\s*|\bno\b\s*)"
    r")$",
    re.IGNORECASE,
)


def join_honesty_corpus(*parts: str) -> str:
    return "\n\n".join(parts)


def sentence_scoped_honesty_prefix(prefix: str) -> str:
    """Keep only the claim sentence/paragraph so prior disclaimers do not suppress matches."""
    cursor = 0

    for match in re.finditer(r"\n\s*\n|[.!?]+\s+", prefix):
        if match.group().startswith("\n"):
            cursor = match.end()
            continue

        period_index = match.start()

        if period_index >= 2 and prefix[period_index - 2 : period_index + 1].lower() == "no.":
            continue

        cursor = match.end()

    return prefix[cursor:].lstrip()


def normalize_honesty_negation_prefix(prefix: str) -> str:
    """Normalize disclaimer text before negation-prefix matching.

    Strips common Markdown decoration and maps punctuation and dash variants to
    spaces so forms like '**Do not** claim:' still match NEGATED_FALSE_CLAIM_PREFIX_RE.
    """
    normalized = prefix.replace("*", "").replace("_", "").replace("`", "")
    normalized = normalized.replace(">", " ")
    normalized = normalized.replace("|", " ")
    normalized = re.sub(r"[,;:.!?]", " ", normalized)
    normalized = re.sub(r"[\u2010-\u2015\u2212—–-]", " ", normalized)
    normalized = re.sub(r"\s+", " ", normalized)

    return normalized.rstrip()


def is_negated_false_claim_before_match(text: str, match_start: int) -> bool:
    prefix = text[max(0, match_start - HONESTY_FALSE_CLAIM_LOOKBACK_CHARS) : match_start]

    if not prefix.strip():
        return False

    scoped_prefix = sentence_scoped_honesty_prefix(prefix)
    normalized_prefix = normalize_honesty_negation_prefix(scoped_prefix)

    return NEGATED_FALSE_CLAIM_PREFIX_RE.search(normalized_prefix) is not None


def first_non_negated_pattern_match(text: str, pattern: re.Pattern[str]) -> Optional[Match[str]]:
    for match in pattern.finditer(text):
        if is_negated_false_claim_before_match(text, match.start()):
            continue

        return match

    return None

HONESTY_FALSE_CLAIM_LOOKBACK_CHARS = 160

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

# Look back a limited number of characters to detect nearby negation/disclaimer phrasing
# immediately preceding a potential "false claim" match (e.g., "not …", "don't claim/assert/say …").
# 160 chars is a pragmatic window sized to cover common short disclaimers plus a small amount of
# intervening text (the regex also bounds the number of words). Increasing it too much can cause
# negation to be picked up from earlier, unrelated sentences/paragraphs; decreasing it can miss
# valid "I do not claim/I'm not saying …" disclaimers that should suppress a match.
HONESTY_FALSE_CLAIM_LOOKBACK_CHARS = 160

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

HONESTY_FALSE_CLAIM_LOOKBACK_CHARS = 160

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