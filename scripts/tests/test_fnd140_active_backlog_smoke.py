#!/usr/bin/env python3
"""Smoke: FND-140 engineering closure noted in ACTIVE_TECHNICAL_BACKLOG changelog."""
from __future__ import annotations

import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ACTIVE = ROOT / "docs/ACTIVE_TECHNICAL_BACKLOG.md"
CLOSEOUT = ROOT / "docs/assurance/FND140_ENGINEERING_CLOSEOUT.md"
RECEIPT_PROJECT = ROOT / "scripts/assurance/fnd140-conditional-receipt/ArchLucidConditionalRiskReceipt.csproj"


class Fnd140ActiveBacklogSmokeTests(unittest.TestCase):
    def test_fnd140_closed_in_changelog_and_row_removed(self) -> None:
        text = ACTIVE.read_text(encoding="utf-8")
        lower = text.lower()
        self.assertIn("closed fnd-137, fnd-138, fnd-139, and fnd-140", lower)
        self.assertIn("disposition suppression", lower)
        self.assertNotIn("| FND-140 |", text)
        self.assertTrue(CLOSEOUT.is_file())
        self.assertTrue(RECEIPT_PROJECT.is_file())


if __name__ == "__main__":
    unittest.main()