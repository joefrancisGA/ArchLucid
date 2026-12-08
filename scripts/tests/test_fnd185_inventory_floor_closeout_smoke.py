#!/usr/bin/env python3
"""Smoke: inventory floor FND-185 decision-record closeout (not AI exposure FND-185)."""
from __future__ import annotations

import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BACKLOG = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
CLOSEOUT = ROOT / "docs" / "assurance" / "FND185_INVENTORY_FLOOR_ENGINEERING_CLOSEOUT.md"
FLOOR = ROOT / "docs" / "securenow" / "INVENTORY_COMPLETENESS_AND_DATA_FLOW_FLOOR.md"


class Fnd185InventoryFloorCloseoutSmokeTests(unittest.TestCase):
    def test_closeout_and_floor_doc_mark_decision_closed(self) -> None:
        closeout = CLOSEOUT.read_text(encoding="utf-8").lower()
        self.assertIn("engineering tracking **closed**", closeout)
        self.assertIn("inventory_completeness_and_data_flow_floor.md", closeout)
        self.assertIn("ai exposure fnd-185", closeout)

        floor = FLOOR.read_text(encoding="utf-8").lower()
        self.assertIn("fnd185_inventory_floor_engineering_closeout.md", floor)
        self.assertIn("engineering closed", floor)

    def test_active_backlog_closed_inventory_bullet_and_no_decision_row(self) -> None:
        text = BACKLOG.read_text(encoding="utf-8")
        lower = text.lower()
        self.assertIn("closed inventory fnd-185", lower)
        self.assertIn("fnd185_inventory_floor_engineering_closeout.md", lower)

        inventory_row = re.search(
            r"\|\s*fnd-185\s*\|\s*inventory completeness and data flow floor",
            lower,
        )
        self.assertIsNone(
            inventory_row,
            "inventory FND-185 Medium decision-record row should be removed",
        )

        ai_row = re.search(
            r"\|\s*fnd-185\s*\|\s*ai workload classification",
            lower,
        )
        self.assertIsNotNone(
            ai_row,
            "AI exposure FND-185 High row should remain while inventory FND-185 closes",
        )

    def test_implementation_rows_still_open(self) -> None:
        lower = BACKLOG.read_text(encoding="utf-8").lower()
        for fid in ("fnd-188", "fnd-189", "fnd-190", "fnd-191", "fnd-192"):
            self.assertIn(f"| {fid} |", lower, f"{fid} should remain on active backlog")


if __name__ == "__main__":
    unittest.main()