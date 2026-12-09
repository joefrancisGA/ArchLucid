#!/usr/bin/env python3
"""Smoke: closed FND-168/170/172 rows removed from ACTIVE_TECHNICAL_BACKLOG table."""

from __future__ import annotations

import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ACTIVE = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
CLOSEOUT = ROOT / "docs" / "assurance" / "FND157_168_170_172_ENGINEERING_CLOSEOUT.md"

_ROW = re.compile(r"^\| (FND-\d+) \|", re.MULTILINE)


class Fnd168170172ActiveBacklogHygieneTests(unittest.TestCase):
    def test_closed_rows_absent_from_active_table(self) -> None:
        text = ACTIVE.read_text(encoding="utf-8")
        self.assertIn("Closed FND-157, FND-168, FND-170, and FND-172", text)
        self.assertIn("Rows removed from the active High table", text)
        table_ids = set(_ROW.findall(text))
        for fnd_id in ("FND-168", "FND-170", "FND-172", "FND-180"):
            self.assertNotIn(fnd_id, table_ids, msg=f"{fnd_id} must not remain in ACTIVE table")
        self.assertNotIn("FND-167", table_ids)

    def test_closeout_doc_present(self) -> None:
        self.assertTrue(CLOSEOUT.is_file())


if __name__ == "__main__":
    unittest.main()