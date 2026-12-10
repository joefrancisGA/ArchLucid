#!/usr/bin/env python3
"""Smoke: FND-006 finding identity ADR and ACTIVE backlog hygiene."""

from __future__ import annotations

import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ADR = ROOT / "docs" / "architecture" / "adrs" / "0112-fnd-006-finding-identity-correlation.md"
CATALOG = ROOT / "schemas" / "findings" / "catalog.json"
SCHEMA = ROOT / "schemas" / "findings" / "identity-correlation" / "1.0.0.schema.json"
CLOSEOUT = ROOT / "docs" / "assurance" / "FND006_ENGINEERING_CLOSEOUT.md"
ACTIVE = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
_ROW = re.compile(r"^\s*\|{1,2}\s*(FND-\d+)\s*\|", re.MULTILINE)


class Fnd006EngineeringCloseoutSmokeTests(unittest.TestCase):
    def test_adr_schema_and_catalog(self) -> None:
        self.assertTrue(ADR.is_file())
        self.assertIn("**Status:** Accepted", ADR.read_text(encoding="utf-8"))
        self.assertTrue(CLOSEOUT.is_file())
        self.assertTrue(SCHEMA.is_file())
        catalog = json.loads(CATALOG.read_text(encoding="utf-8"))
        entry = catalog["records"][0]
        path = ROOT / "schemas" / "findings" / entry["directory"] / entry["schemaFile"]
        self.assertTrue(path.is_file())

    def test_active_changelog_and_row_removed(self) -> None:
        active = ACTIVE.read_text(encoding="utf-8")
        self.assertIn("Closed FND-006", active)
        self.assertNotIn("FND-006", set(_ROW.findall(active)))


if __name__ == "__main__":
    unittest.main()