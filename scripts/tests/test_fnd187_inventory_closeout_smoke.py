#!/usr/bin/env python3
"""Smoke: inventory FND-187 closeout docs and active backlog bulletin (not AI FND-187)."""
from __future__ import annotations

import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BACKLOG = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
CLOSEOUT = ROOT / "docs" / "assurance" / "FND187_INVENTORY_FORENSIC_ARM_ENGINEERING_CLOSEOUT.md"


class Fnd187InventoryCloseoutSmokeTests(unittest.TestCase):
    def test_closeout_documents_merge_and_inventory_scope(self) -> None:
        text = CLOSEOUT.read_text(encoding="utf-8")
        lower = text.lower()
        self.assertIn("inventory forensic arm", lower)
        self.assertIn("#10279", text)
        self.assertIn("engineering **closed**", lower)
        self.assertNotIn("merge fnd-187 when ci green", lower)

    def test_active_backlog_closed_inventory_bullet_and_no_medium_row(self) -> None:
        text = BACKLOG.read_text(encoding="utf-8")
        lower = text.lower()
        self.assertIn("closed inventory fnd-187", lower)
        self.assertIn("fnd187_inventory_forensic_arm_engineering_closeout.md", lower)
        self.assertIn("#10279", text)
        inventory_row = re.search(
            r"\|\s*fnd-187\s*\|\s*forensic whole-resource arm json",
            lower,
        )
        self.assertIsNone(
            inventory_row,
            "inventory FND-187 Medium table row should be removed after closeout",
        )
        self.assertIn("| fnd-188 |", lower)


if __name__ == "__main__":
    unittest.main()