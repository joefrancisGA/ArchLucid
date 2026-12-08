#!/usr/bin/env python3
"""Smoke: FND-137 engineering row closed; owner work on GTM."""
from __future__ import annotations

import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BACKLOG = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
CLOSEOUT = ROOT / "docs" / "assurance" / "FND137_ENGINEERING_CLOSEOUT.md"
GTM = ROOT / "docs" / "go-to-market" / "GTM_BACKLOG.md"


class Fnd137ActiveBacklogSmokeTests(unittest.TestCase):
    def test_fnd137_row_removed_and_gtm_transfer_documented(self) -> None:
        backlog = BACKLOG.read_text(encoding="utf-8").lower()
        self.assertNotIn("| fnd-137 |", backlog)
        closeout = CLOSEOUT.read_text(encoding="utf-8")
        self.assertIn("G-OPS-29", closeout)
        self.assertIn("G-ASSURANCE-46", closeout)
        gtm = GTM.read_text(encoding="utf-8")
        self.assertIn("G-OPS-29", gtm)
        self.assertIn("FND-137", gtm)


if __name__ == "__main__":
    unittest.main()