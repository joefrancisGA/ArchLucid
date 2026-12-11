#!/usr/bin/env python3
"""Smoke: FND-025 threat intelligence adapter contract ADR and ACTIVE backlog hygiene."""
from __future__ import annotations

import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ADR = ROOT / "docs" / "architecture" / "adrs" / "0130-fnd-025-threat-intelligence-adapter-contract.md"
SCHEMA = ROOT / "schemas" / "architecture" / "threat-intelligence-adapter-contract" / "1.0.0.schema.json"
CATALOG = ROOT / "schemas" / "architecture" / "catalog.json"
CLOSEOUT = (
    ROOT
    / "docs"
    / "assurance"
    / "FND025_THREAT_INTELLIGENCE_ADAPTER_CONTRACT_ENGINEERING_CLOSEOUT.md"
)
ACTIVE = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
_ROW = re.compile(r"^\s*\|{1,2}\s*(FND-\d+)\s*\|", re.MULTILINE)


class Fnd025ThreatIntelligenceAdapterContractCloseoutSmokeTests(unittest.TestCase):
    def test_adr_and_catalog(self) -> None:
        self.assertIn("**Status:** Accepted", ADR.read_text(encoding="utf-8"))
        catalog = json.loads(CATALOG.read_text(encoding="utf-8"))
        kinds = [row["kind"] for row in catalog["records"]]
        self.assertIn("architecture.threat-intelligence-adapter-contract", kinds)
        self.assertTrue(SCHEMA.is_file())
        self.assertTrue(CLOSEOUT.is_file())

    def test_fnd025_row_removed(self) -> None:
        active = ACTIVE.read_text(encoding="utf-8")
        self.assertIn("Closed FND-025 for delivered", active)
        table_ids = set(_ROW.findall(active))
        self.assertNotIn("FND-025", table_ids)
        self.assertIn("FND-027", table_ids)


if __name__ == "__main__":
    unittest.main()