#!/usr/bin/env python3
"""Smoke: FND-049 event bus durability ADR and ACTIVE backlog hygiene."""
from __future__ import annotations

import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ADR = ROOT / "docs" / "architecture" / "adrs" / "0154-fnd-049-event-bus-workflow-durability.md"
SCHEMA = ROOT / "schemas" / "architecture" / "event-bus-workflow-durability" / "1.0.0.schema.json"
CATALOG = ROOT / "schemas" / "architecture" / "catalog.json"
CLOSEOUT = ROOT / "docs" / "assurance" / "FND049_EVENT_BUS_WORKFLOW_DURABILITY_ENGINEERING_CLOSEOUT.md"
ACTIVE = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
_ROW = re.compile(r"^\s*\|{1,2}\s*(FND-\d+)\s*\|", re.MULTILINE)


class Fnd049EventBusDurabilityCloseoutSmokeTests(unittest.TestCase):
    def test_adr_and_catalog(self) -> None:
        self.assertIn("**Status:** Accepted", ADR.read_text(encoding="utf-8"))
        catalog = json.loads(CATALOG.read_text(encoding="utf-8"))
        kinds = [row["kind"] for row in catalog["records"]]
        self.assertIn("architecture.event-bus-workflow-durability", kinds)
        self.assertTrue(SCHEMA.is_file())
        self.assertTrue(CLOSEOUT.is_file())

    def test_fnd049_row_removed(self) -> None:
        active = ACTIVE.read_text(encoding="utf-8")
        self.assertIn("Closed FND-049 for delivered", active)
        table_ids = set(_ROW.findall(active))
        self.assertNotIn("FND-049", table_ids)
        self.assertNotIn("FND-060", table_ids)
        self.assertNotIn("FND-057", table_ids)


if __name__ == "__main__":
    unittest.main()