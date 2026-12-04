"""Helpers for the tip release-candidate branch (highest numeric ``RCn``)."""

from __future__ import annotations

import re

_RC_BRANCH = re.compile(r"^RC(\d+)$")


def highest_rc_branch(branch_names: list[str]) -> str | None:
    """Return the highest numeric ``RCn`` branch name, or ``None`` when none exist."""
    ranked: list[tuple[int, str]] = []

    for name in branch_names:
        match = _RC_BRANCH.fullmatch(name)

        if match is None:
            continue

        ranked.append((int(match.group(1)), name))

    if not ranked:
        return None

    return max(ranked, key=lambda item: item[0])[1]


def is_rc_branch(branch_name: str) -> bool:
    return _RC_BRANCH.fullmatch(branch_name) is not None
