#!/usr/bin/env python3
"""Ratchet: focused-api-sql-cases.txt must not shrink accidentally."""

import unittest
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]
CASES = REPO / "scripts/ci/focused-api-sql-cases.txt"

# Batch 31 floor (includes FND-116 commit-output SQL twin row).
MIN_NONEMPTY_CASE_LINES = 48


class FocusedApiSqlCasesCountRatchetTests(unittest.TestCase):
    def test_case_file_meets_minimum_line_floor(self) -> None:
        lines = [
            line.strip()
            for line in CASES.read_text(encoding="utf-8").splitlines()
            if line.strip() and not line.strip().startswith("#")
        ]
        self.assertGreaterEqual(
            len(lines),
            MIN_NONEMPTY_CASE_LINES,
            msg=f"focused-api-sql-cases.txt has {len(lines)} cases; floor is {MIN_NONEMPTY_CASE_LINES}",
        )


if __name__ == "__main__":
    unittest.main()