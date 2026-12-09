#!/usr/bin/env python3
"""Smoke: inventory FND-194 guardrails engineering closeout."""
from __future__ import annotations

import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BACKLOG = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
CLOSEOUT = ROOT / "docs" / "assurance" / "FND194_INVENTORY_GUARDRAILS_ENGINEERING_CLOSEOUT.md"
GET_ORACLE = ROOT / "tests" / "assurance" / "inventory-floor" / "fnd194-forensic-get-budget-oracle-case.json"


class Fnd194InventoryGuardrailsCloseoutSmokeTests(unittest.TestCase):
    def test_closeout_declares_engineering_closed(self) -> None:
        self.assertTrue(CLOSEOUT.is_file())
        text = CLOSEOUT.read_text(encoding="utf-8").lower()
        self.assertIn("engineering **closed**", text)
        self.assertIn("get budget", text)
        self.assertTrue(GET_ORACLE.is_file())

    def test_active_backlog_lists_closed_inventory_bullet(self) -> None:
        backlog_lower = BACKLOG.read_text(encoding="utf-8").lower()
        self.assertIn("closed inventory fnd-194", backlog_lower)
        self.assertIn("fnd194_inventory_guardrails_engineering_closeout.md", backlog_lower)


if __name__ == "__main__":
    unittest.main()