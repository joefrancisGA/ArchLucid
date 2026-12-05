#!/usr/bin/env python3
"""Omit build checks only for a proven Markdown-only PR merge result."""

import argparse
import re
import subprocess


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


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("base", nargs="?", default="")
    parser.add_argument("--output-key", choices=("run_http", "run_checks"), default="run_http")
    args = parser.parse_args()
    print(f"{args.output_key}={str(requires_http(args.base)).lower()}")


if __name__ == "__main__":
    main()
