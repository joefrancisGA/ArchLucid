#!/usr/bin/env python3
"""Smoke: inventory FND-191 collector companion engineering closeout (not AI FND-191)."""
from __future__ import annotations

import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BACKLOG = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
CLOSEOUT = ROOT / "docs" / "assurance" / "FND191_INVENTORY_COLLECTOR_COMPANIONS_ENGINEERING_CLOSEOUT.md"
ORACLE = ROOT / "tests" / "assurance" / "inventory-floor" / "fnd191-collector-companion-oracle.json"


class Fnd191InventoryCollectorCompanionCloseoutSmokeTests(unittest.TestCase):
    def test_closeout_declares_engineering_closed(self) -> None:
        self.assertTrue(CLOSEOUT.is_file())
        text = CLOSEOUT.read_text(encoding="utf-8").lower()
        self.assertIn("engineering **closed**", text)
        self.assertIn("fnd191_engineering_closeout.md", text)

        self.assertTrue(ORACLE.is_file())

    def test_active_backlog_lists_closed_inventory_bullet(self) -> None:
        lower = BACKLOG.read_text(encoding="utf-8").lower()
        self.assertIn("closed inventory fnd-191", lower)
        self.assertIn("fnd191_inventory_collector_companions_engineering_closeout.md", lower)


if __name__ == "__main__":
    unittest.main()