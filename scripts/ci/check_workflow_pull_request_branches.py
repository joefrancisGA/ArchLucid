#!/usr/bin/env python3
"""Fail when a workflow other than ci.yml registers a pull-request gate, or a push
trigger sits outside the trunk allowlist.

``pull_request`` and ``merge_group`` on ``ci.yml`` must still target ``main``/``master``
and must not list ``architecture/``, ``audit/``, ``integration/``, or numbered RC branches.
"""

from __future__ import annotations

import argparse
import re
import sys
from pathlib import Path

_WORKFLOWS_REL = ".github/workflows"
_TRUNK = frozenset({"main", "master"})
_STALE_PREFIXES = ("architecture/", "audit/", "integration/")
_STALE_RC = re.compile(r"^RC\d+$", re.I)
# ci.yml is the only pull_request / merge_group workflow. Satellite proofs stay manual or scheduled.
_PR_GATE_WORKFLOW = "ci.yml"
_PR_GATE_EVENTS = frozenset({"pull_request", "merge_group", "pull_request_target"})
# Push is the trunk corset, CLI publish, the RC release gate, and the disabled CodeQL scanner.
_PUSH_KEEP = frozenset(
    {
        "ui-typecheck-on-push.yml",
        "publish-cli.yml",
        "rc-release-gate.yml",
        "codeql.yml",
    }
)
_ON_KEY = re.compile(r"^  ([A-Za-z0-9_-]+):")
_BLOCK_SCALAR = re.compile(r"^\s*branches:\s*$")
_INLINE_BRANCHES = re.compile(r"^\s*branches:\s*\[(.*)\]\s*(?:#.*)?$")
_LIST_ITEM = re.compile(r"^\s*-\s+(.+?)\s*(?:#.*)?$")


def repo_root() -> Path:
    return Path(__file__).resolve().parents[2]


def on_trigger_keys(text: str) -> set[str]:
    """Return trigger names declared at indent 2 under the workflow ``on:`` block."""
    keys: set[str] = set()
    in_on = False

    for line in text.splitlines():
        if not in_on:
            if line == "on:" or line.startswith("on:"):
                in_on = True

            continue

        if line == "" or line.startswith("#"):
            continue

        if not line.startswith(" "):
            break

        match = _ON_KEY.match(line)

        if match is not None and not line.startswith("   "):
            keys.add(match.group(1))

    return keys


def _collect_branches(block: str) -> list[tuple[int, str]]:
    """Return (line_number, branch_name) pairs from a pull_request or merge_group block."""
    entries: list[tuple[int, str]] = []
    in_branches = False

    for offset, line in enumerate(block.splitlines()):
        if _INLINE_BRANCHES.match(line):
            inner = _INLINE_BRANCHES.match(line).group(1)
            for part in inner.split(","):
                name = part.strip().strip("'\"")
                if name:
                    entries.append((offset + 1, name))
            return entries

        if _BLOCK_SCALAR.match(line):
            in_branches = True
            continue

        if in_branches:
            match = _LIST_ITEM.match(line)
            if match:
                name = match.group(1).strip().strip("'\"")
                if name:
                    entries.append((offset + 1, name))
                continue

            if line.strip() and not line.strip().startswith("#"):
                in_branches = False

    return entries


def _extract_on_blocks(text: str) -> dict[str, str]:
    if not text.startswith("on:"):
        return {}

    blocks: dict[str, str] = {}
    lines = text.splitlines()
    current_key: str | None = None
    current_lines: list[str] = []

    for line in lines[1:]:
        if re.match(r"^[a-zA-Z][\w-]*:", line) and not line.startswith(" "):
            if current_key is not None:
                blocks[current_key] = "\n".join(current_lines)
            current_key = None
            current_lines = []
            continue

        match = re.match(r"^  (pull_request|merge_group|push|workflow_dispatch|workflow_call|schedule|workflow_run):\s*$", line)
        if match:
            if current_key is not None:
                blocks[current_key] = "\n".join(current_lines)
            current_key = match.group(1)
            current_lines = [line]
            continue

        if current_key is not None:
            if re.match(r"^  [a-zA-Z][\w-]*:\s*$", line):
                blocks[current_key] = "\n".join(current_lines)
                current_key = None
                current_lines = []
                continue
            current_lines.append(line)

    if current_key is not None:
        blocks[current_key] = "\n".join(current_lines)

    return blocks


def _check_event_block(
    rel_path: str,
    event_name: str,
    block: str,
    errors: list[str],
) -> None:
    branches = _collect_branches(block)

    if not branches:
        return

    names = {name for _, name in branches}
    has_trunk = bool(names & _TRUNK)

    if event_name in {"pull_request", "merge_group"} and not has_trunk:
        errors.append(
            f"{rel_path}: {event_name} must include main and/or master in branches "
            f"(found: {sorted(names)})",
        )

    for line_no, name in branches:
        if any(name.startswith(prefix) for prefix in _STALE_PREFIXES):
            errors.append(
                f"{rel_path}:{line_no}: stale feature branch target `{name}` on {event_name} "
                "(use main/master only; feature branches are merged)",
            )
        if _STALE_RC.match(name):
            errors.append(
                f"{rel_path}:{line_no}: numbered RC branch `{name}` must not be a pull_request "
                "target (use workflow_dispatch on the RC branch for full CI)",
            )


def check_workflow_file(path: Path, errors: list[str]) -> None:
    text = path.read_text(encoding="utf-8", errors="replace")
    try:
        rel = str(path.relative_to(repo_root()))
    except ValueError:
        rel = str(path)

    keys = on_trigger_keys(text)

    if path.name != _PR_GATE_WORKFLOW and _PR_GATE_EVENTS & keys:
        errors.append(
            f"{rel}: pull_request and merge_group belong only in .github/workflows/ci.yml",
        )

    if "push" in keys and path.name not in _PUSH_KEEP:
        allowed = ", ".join(sorted(_PUSH_KEEP))
        errors.append(
            f"{rel}: push belongs only to the trunk corset, CLI publish, RC release gate, "
            f"and CodeQL (allowed: {allowed})",
        )

    if "pull_request" not in keys and "merge_group" not in keys:
        return

    on_match = re.search(
        r"(?ms)^on:\n(.*?)(?=\n(?:jobs|permissions|concurrency|env):|\Z)",
        text,
    )
    if on_match is None:
        return

    blocks = _extract_on_blocks("on:\n" + on_match.group(1))
    for event_name in ("pull_request", "merge_group"):
        block = blocks.get(event_name)
        if block:
            _check_event_block(rel, event_name, block, errors)


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.parse_args(argv)

    root = repo_root()
    workflows_dir = root / _WORKFLOWS_REL

    if not workflows_dir.is_dir():
        print(f"missing {_WORKFLOWS_REL}", file=sys.stderr)
        return 1

    errors: list[str] = []

    for path in sorted(workflows_dir.glob("*.yml")):
        check_workflow_file(path, errors)

    if errors:
        for error in errors:
            print(error, file=sys.stderr)

        return 1

    print("check_workflow_pull_request_branches: OK")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())