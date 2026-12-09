#!/usr/bin/env python3
"""Resolve recurring Aspects queue merge conflicts after integrating origin/master.

Ledger files are merged by stable record identity (baseline, blob, path, spans, defect_id,
verified). Other conflicted paths keep the current branch (ours) version unless identical to
master, in which case master is taken.
"""
from __future__ import annotations

import argparse
import json
import subprocess
import sys
from pathlib import Path

LEDGER_PATHS = frozenset(
    {
        "docs/engineering/aspects-review-ledger.jsonl",
        "docs/engineering/test-aspects-review-ledger.jsonl",
    }
)

MASTER_PREFER_PATHS = frozenset(
    {
        "ArchLucid.Decisioning/Validation/AgentResultMergeNormalizer.cs",
        "ArchLucid.Decisioning.Tests/Validation/AgentResultMergeNormalizerTests.cs",
    }
)


def run_git(repo: Path, *args: str) -> str:
    completed = subprocess.run(
        ["git", "-C", str(repo), *args],
        check=True,
        capture_output=True,
        text=True,
    )

    return completed.stdout


def identity(record: dict) -> tuple:
    spans = tuple(tuple(pair) for pair in record["spans"])

    return (
        record["baseline"],
        record["blob"],
        record["path"],
        spans,
        record.get("defect_id"),
        record.get("verified") is True,
    )


def read_jsonl_text(text: str) -> list[dict]:
    records: list[dict] = []

    for line in text.splitlines():
        if not line.strip():
            continue

        records.append(json.loads(line))

    return records


def read_jsonl_path(path: Path) -> list[dict]:
    if not path.exists():
        return []

    return read_jsonl_text(path.read_text(encoding="utf-8"))


def write_jsonl_path(path: Path, records: list[dict]) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    lines = [json.dumps(record, sort_keys=True) for record in records]
    path.write_text("\n".join(lines) + ("\n" if lines else ""), encoding="utf-8")


def union_ledger(master_records: list[dict], branch_records: list[dict]) -> list[dict]:
    merged = list(master_records)
    seen = {identity(item) for item in master_records}

    for item in branch_records:
        key = identity(item)

        if key in seen:
            continue

        merged.append(item)
        seen.add(key)

    return merged


def blob_from_index(repo: Path, stage: str, rel_path: str) -> str:
    try:
        return run_git(repo, "show", f":{stage}:{rel_path}")
    except subprocess.CalledProcessError as exc:
        # Do not silently treat missing stages as empty content: this can overwrite files.
        raise RuntimeError(
            f"Failed to read git index stage {stage} for path {rel_path!r} "
            f"(git show :{stage}:{rel_path})."
        ) from exc


def unmerged_paths(repo: Path) -> list[str]:
    output = run_git(repo, "diff", "--name-only", "--diff-filter=U")

    return [line.strip() for line in output.splitlines() if line.strip()]


def resolve_file(repo: Path, rel_path: str) -> None:
    if rel_path in LEDGER_PATHS:
        master_text = blob_from_index(repo, "3", rel_path)
        branch_text = blob_from_index(repo, "2", rel_path)
        merged = union_ledger(read_jsonl_text(master_text), read_jsonl_text(branch_text))
        target = repo / rel_path
        write_jsonl_path(target, merged)
        run_git(repo, "add", "--", rel_path)

        return

    if rel_path in MASTER_PREFER_PATHS:
        master_text = blob_from_index(repo, "3", rel_path)
        branch_text = blob_from_index(repo, "2", rel_path)

        if master_text == branch_text:
            target = repo / rel_path
            target.write_text(master_text, encoding="utf-8")
            run_git(repo, "add", "--", rel_path)

            return

        # Prefer master implementation, then re-apply branch-only test additions if any.
        if rel_path.endswith("Tests.cs"):
            master_text_for_tests = master_text
            branch_text_for_tests = branch_text

            if (
                branch_text_for_tests != master_text_for_tests
                and branch_text_for_tests.startswith(master_text_for_tests)
            ):
                target = repo / rel_path
                target.write_text(branch_text_for_tests, encoding="utf-8")
                run_git(repo, "add", "--", rel_path)

                return

        target = repo / rel_path
        target.write_text(master_text, encoding="utf-8")
        run_git(repo, "add", "--", rel_path)

        return

    # Default: keep branch content for product fixes in the PR.
    branch_text = blob_from_index(repo, "2", rel_path)
    target = repo / rel_path
    target.write_text(branch_text, encoding="utf-8")
    run_git(repo, "add", "--", rel_path)


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--repo", type=Path, default=Path("."))
    args = parser.parse_args()
    repo = args.repo.resolve()
    paths = unmerged_paths(repo)

    if not paths:
        print("No unmerged paths.")
        return 0

    for rel_path in paths:
        resolve_file(repo, rel_path)
        print(f"Resolved {rel_path}")

    remaining = unmerged_paths(repo)

    if remaining:
        print("Still unmerged:", ", ".join(remaining), file=sys.stderr)
        return 2

    return 0


if __name__ == "__main__":
    raise SystemExit(main())