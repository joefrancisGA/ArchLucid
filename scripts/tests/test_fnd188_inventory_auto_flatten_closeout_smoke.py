#!/usr/bin/env python3
"""Smoke: inventory FND-188 auto-flatten closeout (not AI exposure FND-188)."""
from __future__ import annotations

import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BACKLOG = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
CLOSEOUT = ROOT / "docs" / "assurance" / "FND188_INVENTORY_AUTO_FLATTEN_ENGINEERING_CLOSEOUT.md"
FLOOREN = ROOT / "docs" / "securenow" / "INVENTORY_COMPLETENESS_AND_DATA_FLOW_FLOOR.md"


class Fnd188InventoryAutoFlattenCloseoutSmokeTests(unittest.TestCase):
    def test_closeout_and_floor_reference_inventory_auto_flatten(self) -> None:
        closeout = CLOSEOUT.read_text(encoding="utf-8").lower()
        self.assertIn("engineering **closed**", closeout)
        self.assertIn("fnd-187", closeout)
        self.assertIn("ai exposure fnd-188", closeout)
        self.assertIn("azureinventoryforensicarmpropertyautoflattener", closeout)

        floor = FLOOREN.read_text(encoding="utf-8").lower()
        self.assertIn("fnd188_inventory_auto_flatten_engineering_closeout.md", floor)

    def test_active_backlog_closed_inventory_bullet_and_no_medium_row(self) -> None:
        text = BACKLOG.read_text(encoding="utf-8")
        lower = text.lower()
        self.assertIn("closed inventory fnd-188", lower)
        self.assertIn("fnd188_inventory_auto_flatten_engineering_closeout.md", lower)

        inventory_row = re.search(
            r"\|\s*fnd-188\s*\|\s*auto-flatten non-secret arm properties",
            lower,
        )
        self.assertIsNone(
            inventory_row,
            "inventory FND-188 Medium table row should be removed after closeout",
        )

        self.assertIn("| fnd-189 |", lower)

    def test_auto_flattener_source_present(self) -> None:
        path = ROOT / "ArchLucid.Core/AzureExtractor/AzureInventoryForensicArmPropertyAutoFlattener.cs"
        self.assertTrue(path.is_file())


if __name__ == "__main__":
    unittest.main()