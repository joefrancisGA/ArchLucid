#!/usr/bin/env python3
"""Smoke: FND-022 data sensitivity blast-radius ADR and ACTIVE backlog hygiene."""
from __future__ import annotations

import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ADR = ROOT / "docs" / "architecture" / "adrs" / "0127-fnd-022-data-sensitivity-blast-radius.md"
SCHEMA = ROOT / "schemas" / "architecture" / "data-sensitivity-blast-radius" / "1.0.0.schema.json"
CATALOG = ROOT / "schemas" / "architecture" / "catalog.json"
CLOSEOUT = ROOT / "docs" / "assurance" / "FND022_DATA_SENSITIVITY_BLAST_RADIUS_ENGINEERING_CLOSEOUT.md"
ACTIVE = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
_ROW = re.compile(r"^\s*\|{1,2}\s*(FND-\d+)\s*\|", re.MULTILINE)


class Fnd022DataSensitivityBlastRadiusCloseoutSmokeTests(unittest.TestCase):
    def test_adr_and_catalog(self) -> None:
        self.assertIn("**Status:** Accepted", ADR.read_text(encoding="utf-8"))
        catalog = json.loads(CATALOG.read_text(encoding="utf-8"))
        kinds = [row["kind"] for row in catalog["records"]]
        self.assertIn("architecture.data-sensitivity-blast-radius", kinds)
        self.assertTrue(SCHEMA.is_file())
        self.assertTrue(CLOSEOUT.is_file())

    def test_fnd022_row_removed(self) -> None:
        active = ACTIVE.read_text(encoding="utf-8")
        self.assertIn("Closed FND-022 for delivered", active)
        self.assertNotIn("FND-022", set(_ROW.findall(active)))
        self.assertIn("FND-024", set(_ROW.findall(active)))


if __name__ == "__main__":
    unittest.main()