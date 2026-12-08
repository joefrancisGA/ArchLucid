#!/usr/bin/env python3
"""Smoke: FND-140 engineering row closed; owner work on GTM."""
from __future__ import annotations

import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BACKLOG = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
CLOSEOUT = ROOT / "docs" / "assurance" / "FND140_ENGINEERING_CLOSEOUT.md"
GTM = ROOT / "docs" / "go-to-market" / "GTM_BACKLOG.md"


class Fnd140ActiveBacklogSmokeTests(unittest.TestCase):
    def test_fnd140_row_removed_and_gtm_transfer_documented(self) -> None:
        backlog = BACKLOG.read_text(encoding="utf-8").lower()
        self.assertNotIn("| fnd-140 |", backlog)
        closeout = CLOSEOUT.read_text(encoding="utf-8")
        self.assertIn("G-ASSURANCE-46", closeout)
        self.assertIn("FND140_CONDITIONAL_RISK_ACCEPTANCE.md", closeout)
        gtm = GTM.read_text(encoding="utf-8")
        self.assertIn("G-ASSURANCE-46", gtm)
        self.assertIn("FND-140", gtm)


if __name__ == "__main__":
    unittest.main()