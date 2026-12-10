#!/usr/bin/env python3
"""Smoke: FND-002 cross-product catalog ADR and ACTIVE backlog hygiene."""

from __future__ import annotations

import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ADR = ROOT / "docs" / "architecture" / "adrs" / "0108-fnd-002-versioned-cross-product-contracts.md"
CATALOG = ROOT / "schemas" / "cross-product" / "catalog.json"
CLOSEOUT = ROOT / "docs" / "assurance" / "FND002_ENGINEERING_CLOSEOUT.md"
ACTIVE = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
_ROW = re.compile(r"^\s*\|{1,2}\s*(FND-\d+)\s*\|", re.MULTILINE)


class Fnd002EngineeringCloseoutSmokeTests(unittest.TestCase):
    def test_adr_and_catalog(self) -> None:
        self.assertTrue(ADR.is_file())
        self.assertIn("**Status:** Accepted", ADR.read_text(encoding="utf-8"))
        self.assertTrue(CLOSEOUT.is_file())
        catalog = json.loads(CATALOG.read_text(encoding="utf-8"))
        contracts = catalog["contracts"]
        self.assertEqual(len(contracts), 6)
        for entry in contracts:
            schema = ROOT / "schemas" / "cross-product" / entry["directory"] / entry["schemaFile"]
            self.assertTrue(schema.is_file(), msg=str(schema))

    def test_active_changelog_and_row_removed(self) -> None:
        active = ACTIVE.read_text(encoding="utf-8")
        self.assertIn("Closed FND-002", active)
        self.assertNotIn("FND-002", set(_ROW.findall(active)))


if __name__ == "__main__":
    unittest.main()