"""Validate fast-core corset shard manifest project lists."""

from __future__ import annotations

import json
from pathlib import Path


def repo_root() -> Path:
    return Path(__file__).resolve().parents[2]


def load_shard_projects(manifest: Path | None = None) -> dict[str, list[str]]:
    path = manifest or (repo_root() / "scripts" / "ci" / "fast_core_corset_shards.json")
    payload = json.loads(path.read_text(encoding="utf-8"))
    return {shard["id"]: list(shard["projects"]) for shard in payload["shards"]}


def verify_shard_manifest(manifest: Path | None = None) -> dict[str, int | list[str]]:
    shard_projects = load_shard_projects(manifest)
    if not shard_projects:
        raise ValueError("fast-core corset manifest has no shards")

    missing_projects: list[str] = []
    seen: dict[str, str] = {}
    duplicates: list[str] = []
    for shard_id, projects in shard_projects.items():
        if not projects:
            raise ValueError(f"shard {shard_id} has no projects")

        for project in projects:
            project_path = repo_root() / project
            if not project_path.is_file():
                missing_projects.append(project)

            prior = seen.get(project)
            if prior is not None and prior != shard_id:
                duplicates.append(f"{project} in {prior} and {shard_id}")
            else:
                seen[project] = shard_id

    if missing_projects:
        raise ValueError(f"missing csproj files: {missing_projects[:10]}")

    if duplicates:
        raise ValueError(f"duplicate project across shards: {duplicates[:10]}")

    return {
        "shards": len(shard_projects),
        "projects": len(seen),
        "shardIds": sorted(shard_projects.keys()),
    }