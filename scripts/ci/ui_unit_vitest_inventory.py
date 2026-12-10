"""Discover archlucid-ui unit test files and match them to Vitest shard manifests."""

from __future__ import annotations

import json
from fnmatch import fnmatch
from pathlib import Path

TEST_SUFFIXES = (".test.ts", ".test.tsx", ".spec.ts", ".spec.tsx")


def repo_root() -> Path:
    return Path(__file__).resolve().parents[2]


def ui_root() -> Path:
    return repo_root() / "archlucid-ui"


def load_shard_paths(manifest: Path | None = None) -> dict[str, list[str]]:
    path = manifest or (repo_root() / "scripts" / "ci" / "ui_unit_vitest_shards.json")
    payload = json.loads(path.read_text(encoding="utf-8"))
    return {shard["id"]: list(shard["paths"]) for shard in payload["shards"]}


def discover_unit_test_files(ui_root_path: Path | None = None) -> list[str]:
    root = ui_root_path or ui_root()
    files: list[str] = []
    for search_root in (root / "src", root / "scripts"):
        if not search_root.is_dir():
            continue

        for path in search_root.rglob("*"):
            if not path.is_file():
                continue

            if path.name.endswith(TEST_SUFFIXES):
                files.append(path.relative_to(root).as_posix())

    return sorted(set(files))


def path_matches_glob(relative_path: str, glob_pattern: str) -> bool:
    if "*" not in glob_pattern:
        if relative_path == glob_pattern:
            return True

        prefix = glob_pattern.rstrip("/") + "/"
        return relative_path.startswith(prefix)

    if glob_pattern.count("*") == 1 and "/" in glob_pattern:
        prefix, suffix = glob_pattern.split("*", 1)
        if "/" not in suffix and relative_path.startswith(prefix):
            rest = relative_path[len(prefix) :]
            if "/" not in rest:
                return fnmatch(rest, f"*{suffix}")

    return fnmatch(relative_path, glob_pattern)


def partition_errors(shard_paths: dict[str, list[str]], tests: list[str]) -> tuple[list[str], list[str]]:
    unassigned: list[str] = []
    ambiguous: list[str] = []
    for relative_path in tests:
        matches = [
            shard_id
            for shard_id, patterns in shard_paths.items()
            if any(path_matches_glob(relative_path, pattern) for pattern in patterns)
        ]

        if len(matches) == 0:
            unassigned.append(relative_path)
        elif len(matches) > 1:
            ambiguous.append(f"{relative_path} -> {matches}")

    return unassigned, ambiguous


def verify_shard_partition(manifest: Path | None = None) -> dict[str, int]:
    shard_paths = load_shard_paths(manifest)
    tests = discover_unit_test_files()
    if not tests:
        raise ValueError("expected at least one archlucid-ui unit test file")

    unassigned, ambiguous = partition_errors(shard_paths, tests)
    if unassigned:
        raise ValueError(f"unit tests not covered by any shard: {unassigned[:10]}")

    if ambiguous:
        raise ValueError(f"unit tests matched multiple shards: {ambiguous[:10]}")

    per_shard: dict[str, int] = {shard_id: 0 for shard_id in shard_paths}
    for relative_path in tests:
        for shard_id, patterns in shard_paths.items():
            if any(path_matches_glob(relative_path, pattern) for pattern in patterns):
                per_shard[shard_id] += 1
                break

    return {"discovered": len(tests), "shards": len(shard_paths), **per_shard}