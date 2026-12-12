#!/usr/bin/env python3
"""Smoke: FND-060 ADR succession ADR and ACTIVE backlog hygiene."""
from __future__ import annotations

import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ADR = (
    ROOT
    / "docs"
    / "architecture"
    / "adrs"
    / "0165-fnd-060-architectural-decision-records-succession.md"
)
SCHEMA = (
    ROOT / "schemas" / "architecture" / "architectural-decision-records-succession" / "1.0.0.schema.json"
)
CATALOG = ROOT / "schemas" / "architecture" / "catalog.json"
CLOSEOUT = (
    ROOT
    / "docs"
    / "assurance"
    / "FND060_ARCHITECTURAL_DECISION_RECORDS_SUCCESSION_ENGINEERING_CLOSEOUT.md"
)
ACTIVE = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
_ROW = re.compile(r"^\s*\|{1,2}\s*(FND-\d+)\s*\|", re.MULTILINE)


class Fnd060SuccessionCloseoutSmokeTests(unittest.TestCase):
    def test_adr_and_catalog(self) -> None:
        self.assertIn("**Status:** Accepted", ADR.read_text(encoding="utf-8"))
        catalog = json.loads(CATALOG.read_text(encoding="utf-8"))
        kinds = [row["kind"] for row in catalog["records"]]
        self.assertIn("architecture.architectural-decision-records-succession", kinds)
        self.assertTrue(SCHEMA.is_file())
        self.assertTrue(CLOSEOUT.is_file())

    def test_fnd060_row_removed(self) -> None:
        active = ACTIVE.read_text(encoding="utf-8")
        self.assertIn("Closed FND-060 for delivered", active)
        table_ids = set(_ROW.findall(active))
        self.assertNotIn("FND-060", table_ids)
        self.assertNotIn("FND-057", table_ids)


if __name__ == "__main__":
    unittest.main()