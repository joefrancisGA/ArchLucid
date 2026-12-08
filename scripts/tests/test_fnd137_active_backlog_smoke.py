#!/usr/bin/env python3
"""Smoke: FND-137 active backlog row names shipped engineering and open gates."""
from __future__ import annotations

import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BACKLOG = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"


class Fnd137ActiveBacklogSmokeTests(unittest.TestCase):
    def test_fnd137_row_documents_shipped_slice_and_open_gates(self) -> None:
        text = BACKLOG.read_text(encoding="utf-8")
        lower = text.lower()
        self.assertIn("| fnd-137 |", lower)
        self.assertIn("fnd137_engineering_closeout.md", lower)
        self.assertIn("fnd-136", lower)
        self.assertIn("fnd-140", lower)
        self.assertIn("row open until", lower)


if __name__ == "__main__":
    unittest.main()