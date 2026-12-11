#!/usr/bin/env python3
"""Smoke: FND-024 continuous asset discovery schedule ADR and ACTIVE backlog hygiene."""
from __future__ import annotations

import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ADR = ROOT / "docs" / "architecture" / "adrs" / "0129-fnd-024-continuous-asset-discovery-schedule.md"
SCHEMA = ROOT / "schemas" / "architecture" / "continuous-asset-discovery-schedule" / "1.0.0.schema.json"
CATALOG = ROOT / "schemas" / "architecture" / "catalog.json"
CLOSEOUT = (
    ROOT
    / "docs"
    / "assurance"
    / "FND024_CONTINUOUS_ASSET_DISCOVERY_SCHEDULE_ENGINEERING_CLOSEOUT.md"
)
ACTIVE = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
_ROW = re.compile(r"^\s*\|{1,2}\s*(FND-\d+)\s*\|", re.MULTILINE)


class Fnd024ContinuousAssetDiscoveryScheduleCloseoutSmokeTests(unittest.TestCase):
    def test_adr_and_catalog(self) -> None:
        self.assertIn("**Status:** Accepted", ADR.read_text(encoding="utf-8"))
        catalog = json.loads(CATALOG.read_text(encoding="utf-8"))
        kinds = [row["kind"] for row in catalog["records"]]
        self.assertIn("architecture.continuous-asset-discovery-schedule", kinds)
        self.assertTrue(SCHEMA.is_file())
        self.assertTrue(CLOSEOUT.is_file())

    def test_fnd024_row_removed(self) -> None:
        active = ACTIVE.read_text(encoding="utf-8")
        self.assertIn("Closed FND-024 for delivered", active)
        table_ids = set(_ROW.findall(active))
        self.assertNotIn("FND-024", table_ids)
        self.assertIn("FND-029", table_ids)


if __name__ == "__main__":
    unittest.main()