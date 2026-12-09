"""Shared helpers for scripts/ci/tests."""

from __future__ import annotations

import sys
from pathlib import Path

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


def read_text_union(*paths: Path) -> str:
    return "".join(path.read_text(encoding="utf-8") for path in paths if path.is_file())


def read_controller_union(controller_path: Path) -> str:
    """Read a controller file and any sibling partials (Foo.cs + Foo.*.cs)."""
    directory = controller_path.parent
    stem = controller_path.stem
    partials = sorted(directory.glob(f"{stem}.*.cs"))
    return read_text_union(controller_path, *partials)
