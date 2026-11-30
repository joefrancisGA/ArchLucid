#!/usr/bin/env python3
"""Omit FND-011 SQL only for a proven docs-only PR merge result."""

import re
import subprocess
import sys


def _git(*args: str) -> bytes | None:
    try:
        return subprocess.check_output(["git", *args], stderr=subprocess.DEVNULL)
    except (OSError, subprocess.CalledProcessError):
        return None


def requires_http(base: str) -> bool:
    parent = _git("rev-parse", "--verify", "HEAD^1")
    if not re.fullmatch(r"[a-f0-9]{40}", base) or parent is None or parent.strip() != base.encode():
        return True
    # Require an actual PR merge and inspect both sides of renames as paths.
    if _git("rev-parse", "--verify", "HEAD^2") is None:
        return True
    diff = _git("diff", "--no-renames", "--name-only", "-z", base, "HEAD", "--")
    if not diff:
        return True
    paths = diff.rstrip(b"\x00").split(b"\x00")
    return not all(path.startswith(b"docs/") and path.endswith(b".md") for path in paths)


if __name__ == "__main__":
    print("run_http=" + str(len(sys.argv) != 2 or requires_http(sys.argv[1])).lower())
