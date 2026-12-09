#!/usr/bin/env python3
"""Record Aspects backend systematic reviews from a JSON batch file.

The default command is `aspects-backend`; use `--command` to override the lane
(e.g., frontend) when needed.
"""
from __future__ import annotations

import argparse
import json
import subprocess
import sys
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(REPO / "scripts"))

from aspects_commands import record_lane_review  # noqa: E402
from aspects_review_evidence import parse_spans, read_records, git_blob_text  # noqa: E402


def covered_systematic_lines(ledger: list[dict], path: str, blob: str) -> set[int]:
    lines: set[int] = set()

    for row in ledger:
        if row.get("verified") is not True:
            continue

        if row.get("path") != path or row.get("blob") != blob:
            continue

        if row.get("review_track") != "systematic":
            continue

        if row.get("review_outcome") not in {"clean", "defect"}:
            continue

        for lo, hi in row.get("spans", []):
            lines.update(range(int(lo), int(hi) + 1))

    return lines


def nonblank_span_strings(source_lines: list[str], *, skip_lines: set[int]) -> list[str]:
    spans: list[str] = []
    start: int | None = None

    for line_no, line in enumerate(source_lines, start=1):
        if not line.strip():
            if start is not None:
                end = line_no - 1
                spans.append(f"{start}-{end}" if end > start else str(start))
                start = None

            continue

        if line_no in skip_lines:
            if start is not None:
                end = line_no - 1
                spans.append(f"{start}-{end}" if end > start else str(start))
                start = None

            continue

        if start is None:
            start = line_no

    if start is not None:
        end = len(source_lines)

        while end >= start and not source_lines[end - 1].strip():
            end -= 1

        if end >= start:
            spans.append(f"{start}-{end}" if end > start else str(start))

    if not spans:
        raise ValueError("No remaining nonblank lines to record")

    parse_spans(spans)

    return spans


def remaining_nonblank_span_strings(
    repo: Path,
    baseline: str,
    path: str,
    blob: str,
    ledger: list[dict],
) -> list[str]:
    source = git_blob_text(repo, f"{baseline}:{path}").split("\n")

    if source and not source[-1]:
        source.pop()

    covered = covered_systematic_lines(ledger, path, blob)

    return nonblank_span_strings(source, skip_lines=covered)


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--baseline", required=True)
    parser.add_argument("--batch", type=Path, required=True)
    parser.add_argument(
        "--command",
        default="aspects-backend",
        choices=("aspects-backend", "aspects-front-end", "aspects-frontend"),
    )
    args = parser.parse_args()

    batch = json.loads(args.batch.read_text(encoding="utf-8"))
    ledger_path = REPO / "docs" / "engineering" / "aspects-review-ledger.jsonl"
    ledger = read_records(ledger_path)
    appended = 0

    # Resolve all baseline:path entries in a single git invocation to avoid
    # spawning a subprocess per batch item.
    specs = [f"{args.baseline}:{item['path']}" for item in batch]
    blob_lines = subprocess.check_output(
        ["git", "-C", str(REPO), "rev-parse", *specs],
        text=True,
    ).splitlines()

    for i, item in enumerate(batch):
        path = item["path"]
        blob = blob_lines[i].strip()
        spans = item.get("spans")

        if spans is None:
            try:
                spans = remaining_nonblank_span_strings(REPO, args.baseline, path, blob, ledger)
            except ValueError as error:
                if "No remaining nonblank lines" in str(error):
                    print(json.dumps({"skipped": path, "review_id": item["review_id"], "reason": "blob_already_systematically_covered"}))
                    continue

                raise

        ok = record_lane_review(
            REPO,
            args.command,
            args.baseline,
            path,
            spans,
            item["review_id"],
            item["outcome"],
            item.get("defect_id"),
            notes=item.get("notes"),
            architecture_status=item.get("architecture_status", "not-assessed"),
        )

        if ok:
            appended += 1
            ledger = read_records(ledger_path)

    print(json.dumps({"appended": appended, "batch_size": len(batch)}))


if __name__ == "__main__":
    main()