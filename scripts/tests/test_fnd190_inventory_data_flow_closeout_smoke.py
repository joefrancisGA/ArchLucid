#!/usr/bin/env python3
"""Smoke: inventory FND-190 data-flow floor engineering closeout doc exists."""
from __future__ import annotations

import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BACKLOG = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
CLOSEOUT = ROOT / "docs" / "assurance" / "FND190_INVENTORY_DATA_FLOW_FLOOR_ENGINEERING_CLOSEOUT.md"


class Fnd190InventoryDataFlowCloseoutSmokeTests(unittest.TestCase):
    def test_inventory_closeout_doc_exists_and_is_not_ai_exposure(self) -> None:
        self.assertTrue(CLOSEOUT.is_file())
        text = CLOSEOUT.read_text(encoding="utf-8")
        self.assertIn("inventory data-flow floor", text.lower())
        self.assertIn("Not", text)
        self.assertIn("FND190_ENGINEERING_CLOSEOUT.md", text)
        self.assertIn("engineering **closed**", text.lower())

    def test_active_backlog_lists_closed_inventory_bullet(self) -> None:
        self.assertTrue(BACKLOG.is_file())
        lower = BACKLOG.read_text(encoding="utf-8").lower()
        self.assertIn("closed inventory fnd-190", lower)
        self.assertIn("fnd190_inventory_data_flow_floor_engineering_closeout.md", lower)


if __name__ == "__main__":
    unittest.main()