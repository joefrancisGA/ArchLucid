#!/usr/bin/env python3
"""Classify CI check failures as infrastructure vs product/code (#5390)."""
from __future__ import annotations
import argparse
import json
import re
import sys

INFRA_PATTERNS = (
    re.compile(r"runner|disk|ENOSPC|No space|timeout|timed out|503|502|rate limit", re.I),
    re.compile(r"docker pull|download.*failed|artifact.*failed", re.I),
    re.compile(r"service unavailable|internal server error", re.I),
    re.compile(r"cancelled|startup failure", re.I),
)
CODE_PATTERNS = (
    re.compile(r"Assert\.| Xunit| test failed|error CS\d+|FAILED \(", re.I),
    re.compile(r"npm ERR!|eslint|vitest", re.I),
    re.compile(r"Traceback \(most recent", re.I),
)


def classify_line(line: str) -> str:
    text = line.strip()
    if not text:
        return "empty"
    if any(p.search(text) for p in INFRA_PATTERNS):
        return "infrastructure"
    if any(p.search(text) for p in CODE_PATTERNS):
        return "code_or_test"
    return "unknown"


def classify_blob(blob: str) -> dict[str, int]:
    counts = {"infrastructure": 0, "code_or_test": 0, "unknown": 0, "empty": 0}
    for line in blob.splitlines():
        counts[classify_line(line)] += 1
    return counts


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--input", type=argparse.FileType("r", encoding="utf-8"), default=sys.stdin)
    parser.add_argument("--json", action="store_true")
    args = parser.parse_args(argv)
    blob = args.input.read()
    counts = classify_blob(blob)
    disposition = "unknown"
    if counts["code_or_test"] > counts["infrastructure"]:
        disposition = "code_or_test"
    elif counts["infrastructure"] > 0:
        disposition = "infrastructure"
    payload = {"disposition": disposition, "line_counts": counts}
    if args.json:
        print(json.dumps(payload))
    else:
        print(f"CI failure triage disposition: {disposition} ({counts})")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
