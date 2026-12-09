#!/usr/bin/env python3
"""Smoke: inventory comprehensive-collection guardrails use FND-194 (not AI-exposure FND-192)."""
from __future__ import annotations

import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BACKLOG = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
FLOOR = ROOT / "docs" / "securenow" / "INVENTORY_COMPLETENESS_AND_DATA_FLOW_FLOOR.md"
CLOSEOUT_187 = ROOT / "docs" / "assurance" / "FND187_INVENTORY_FORENSIC_ARM_ENGINEERING_CLOSEOUT.md"
PROGRESS_194 = ROOT / "docs" / "assurance" / "FND194_INVENTORY_GUARDRAILS_ENGINEERING_PROGRESS.md"


class Fnd194InventoryGuardrailsIdSmokeTests(unittest.TestCase):
    def test_backlog_uses_fnd194_for_guardrails_row(self) -> None:
        text = BACKLOG.read_text(encoding="utf-8").lower()
        guardrails = re.search(
            r"\|\s*fnd-194\s*\|\s*comprehensive collection cost and size guardrails",
            text,
        )
        self.assertIsNotNone(guardrails)

        collision = re.search(
            r"\|\s*fnd-192\s*\|\s*comprehensive collection cost and size guardrails",
            text,
        )
        self.assertIsNone(collision)

    def test_floor_doc_and_fnd187_closeout_reference_fnd194(self) -> None:
        floor = FLOOR.read_text(encoding="utf-8")
        self.assertIn("FND-194", floor)
        self.assertNotIn(
            "8. **FND-192** — Reader-only GET budget",
            floor,
        )

        closeout = CLOSEOUT_187.read_text(encoding="utf-8")
        self.assertIn("FND-194", closeout)
        self.assertIn("fnd-194", closeout.lower())

    def test_fnd194_engineering_progress_doc_exists(self) -> None:
        self.assertTrue(PROGRESS_194.is_file())
        text = PROGRESS_194.read_text(encoding="utf-8")
        self.assertIn("in progress", text.lower())
        self.assertIn("GET budget", text)


if __name__ == "__main__":
    unittest.main()